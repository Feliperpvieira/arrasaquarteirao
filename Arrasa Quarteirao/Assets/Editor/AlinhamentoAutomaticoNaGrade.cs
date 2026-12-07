using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Alinha automaticamente à grade, no Editor, os objetos que têm o componente
/// AlinharNaGrade habilitado. A regra de alinhamento é a de
/// AlinharBordasNaGrade.AlinharObjeto: move só em X e Z para que as bordas caiam
/// nas linhas da grade.
///
/// Quando o alinhamento acontece:
/// - Ao mover ou escalar o objeto (ferramentas da Scene ou campos do Inspector),
///   ou um pai ou filho dele, já que isso muda a caixa do objeto marcado.
/// - Ao criar o objeto na cena (arrastar o prefab, duplicar, colar, desfazer uma
///   exclusão).
/// - Ao adicionar o componente ao objeto, ou religar a caixa dele no Inspector.
/// - Quando as instâncias de um prefab são atualizadas porque o asset mudou (por
///   exemplo, ao adicionar AlinharNaGrade ao prefab ou mudar a escala dele).
///
/// Quando NÃO acontece:
/// - Ao girar o objeto (só posição e escala disparam o alinhamento).
/// - Ao abrir uma cena: objetos que já estavam fora da grade só são alinhados
///   quando forem mexidos.
/// - Em objetos com o componente desligado ou inativos na hierarquia.
/// - No modo de edição de prefab (Prefab Mode) e durante o Play Mode.
///
/// O alinhamento espera o fim do gesto: enquanto o mouse estiver arrastando uma
/// alça na Scene ou um campo no Inspector, o objeto segue o mouse livremente e
/// encaixa na grade ao soltar. Ele é gravado como um passo próprio de Undo,
/// chamado "Alinhar à grade (automático)": o primeiro Ctrl+Z desfaz só o
/// encaixe e o segundo desfaz o movimento.
/// </summary>
[InitializeOnLoad]
public static class AlinhamentoAutomaticoNaGrade
{
    const string NomeDoUndo = "Alinhar à grade (automático)";

    /// <summary>
    /// Marcadores esperando para serem alinhados. O HashSet evita alinhar o mesmo
    /// objeto mais de uma vez por gesto.
    /// </summary>
    static readonly HashSet<AlinharNaGrade> pendentes = new HashSet<AlinharNaGrade>();

    /// <summary>
    /// Registra os callbacks do Editor. O construtor estático roda sempre que os
    /// scripts são recompilados e quando o Unity abre o projeto, por causa do
    /// atributo InitializeOnLoad.
    /// </summary>
    static AlinhamentoAutomaticoNaGrade()
    {
        Undo.postprocessModifications += AoModificarPropriedades;
        ObjectChangeEvents.changesPublished += AoPublicarMudancas;
        EditorApplication.update += ProcessarPendentes;
    }

    /// <summary>
    /// Recebe as mudanças de propriedades gravadas no Undo (ferramentas de mover e
    /// escalar, campos do Inspector). Só enfileira os objetos afetados; o
    /// alinhamento em si acontece em ProcessarPendentes. A lista é devolvida sem
    /// alterações, como o Unity exige.
    /// </summary>
    static UndoPropertyModification[] AoModificarPropriedades(UndoPropertyModification[] modificacoes)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return modificacoes;

        foreach (UndoPropertyModification mod in modificacoes)
        {
            PropertyModification valor = mod.currentValue;
            if (valor == null || valor.target == null)
                continue;

            Transform t = valor.target as Transform;
            if (t != null)
            {
                if (EhPosicaoOuEscala(valor.propertyPath))
                    EnfileirarAfetados(t);
                continue;
            }

            // Religar a caixa do componente no Inspector conta como pedido de
            // alinhamento. Desligar também passa por aqui, mas ProcessarPendentes
            // ignora marcadores desligados.
            AlinharNaGrade marcador = valor.target as AlinharNaGrade;
            if (marcador != null && valor.propertyPath == "m_Enabled")
                pendentes.Add(marcador);
        }
        return modificacoes;
    }

    /// <summary>
    /// Nomes internos das propriedades do Transform que mudam posição e escala.
    /// Rotação (m_LocalRotation, m_LocalEulerAnglesHint) fica de fora.
    /// </summary>
    static bool EhPosicaoOuEscala(string caminho)
    {
        return caminho.StartsWith("m_LocalPosition") || caminho.StartsWith("m_LocalScale");
    }

    /// <summary>
    /// Enfileira os marcadores afetados pela mudança de um Transform: o marcador
    /// mais próximo dele para cima (o próprio objeto ou um pai, cuja caixa inclui
    /// este filho) e todos os marcadores abaixo dele (filhos que se moveram junto).
    /// </summary>
    static void EnfileirarAfetados(Transform t)
    {
        AlinharNaGrade acima = t.GetComponentInParent<AlinharNaGrade>();
        if (acima != null)
            pendentes.Add(acima);

        foreach (AlinharNaGrade abaixo in t.GetComponentsInChildren<AlinharNaGrade>())
            pendentes.Add(abaixo);
    }

    /// <summary>
    /// Recebe os eventos de mudança estrutural da cena e enfileira os marcadores
    /// dos objetos criados, dos objetos que ganharam componente e das instâncias
    /// de prefab atualizadas a partir do asset. Os demais tipos de evento são
    /// ignorados.
    /// </summary>
    static void AoPublicarMudancas(ref ObjectChangeEventStream fluxo)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        for (int i = 0; i < fluxo.length; i++)
        {
            switch (fluxo.GetEventType(i))
            {
                case ObjectChangeKind.CreateGameObjectHierarchy:
                {
                    CreateGameObjectHierarchyEventArgs criado;
                    fluxo.GetCreateGameObjectHierarchyEvent(i, out criado);
                    EnfileirarPorId(criado.instanceId);
                    break;
                }
                case ObjectChangeKind.ChangeGameObjectStructure:
                {
                    ChangeGameObjectStructureEventArgs estrutura;
                    fluxo.GetChangeGameObjectStructureEvent(i, out estrutura);
                    EnfileirarPorId(estrutura.instanceId);
                    break;
                }
                case ObjectChangeKind.UpdatePrefabInstances:
                {
                    UpdatePrefabInstancesEventArgs atualizados;
                    fluxo.GetUpdatePrefabInstancesEvent(i, out atualizados);
                    foreach (int id in atualizados.instanceIds)
                        EnfileirarPorId(id);
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Enfileira todos os marcadores do GameObject indicado e dos filhos dele.
    /// Ids que não correspondem a um GameObject (já destruído, por exemplo) são
    /// ignorados.
    /// </summary>
    static void EnfileirarPorId(int instanceId)
    {
        GameObject go = EditorUtility.InstanceIDToObject(instanceId) as GameObject;
        if (go == null)
            return;

        foreach (AlinharNaGrade marcador in go.GetComponentsInChildren<AlinharNaGrade>())
            pendentes.Add(marcador);
    }

    /// <summary>
    /// Roda a cada atualização do Editor. Enquanto houver um controle sendo
    /// arrastado (GUIUtility.hotControl diferente de zero), espera; quando o gesto
    /// termina, alinha todos os pendentes num único passo de Undo.
    /// </summary>
    static void ProcessarPendentes()
    {
        if (pendentes.Count == 0)
            return;

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            pendentes.Clear();
            return;
        }

        if (GUIUtility.hotControl != 0)
            return;

        // Copia e limpa antes de alinhar: o próprio alinhamento grava mudanças de
        // posição, que voltam por AoModificarPropriedades e enfileiram os mesmos
        // objetos. Na rodada seguinte eles já estão na grade e não se movem.
        List<AlinharNaGrade> lista = new List<AlinharNaGrade>(pendentes);
        pendentes.Clear();

        // Pais antes de filhos: quando há marcadores aninhados, o filho é alinhado
        // depois que o pai já terminou de se mover.
        lista.RemoveAll(m => !DeveAlinhar(m));
        if (lista.Count == 0)
            return;
        lista.Sort((a, b) => Profundidade(a.transform).CompareTo(Profundidade(b.transform)));

        // Garante que os bounds dos colisores (usados quando o objeto não tem
        // renderer) reflitam as posições atuais.
        Physics.SyncTransforms();

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(NomeDoUndo);
        int grupoDeUndo = Undo.GetCurrentGroup();

        foreach (AlinharNaGrade marcador in lista)
            AlinharBordasNaGrade.AlinharObjeto(marcador.transform);

        Undo.CollapseUndoOperations(grupoDeUndo);
    }

    /// <summary>
    /// Decide se um marcador enfileirado deve ser alinhado: precisa ainda existir,
    /// estar habilitado num objeto ativo e pertencer a uma cena comum aberta no
    /// Editor (não a um asset de prefab nem à cena de prévia do Prefab Mode).
    /// </summary>
    static bool DeveAlinhar(AlinharNaGrade marcador)
    {
        if (marcador == null)
            return false;
        if (!marcador.enabled || !marcador.gameObject.activeInHierarchy)
            return false;
        if (EditorUtility.IsPersistent(marcador))
            return false;

        UnityEngine.SceneManagement.Scene cena = marcador.gameObject.scene;
        return cena.IsValid() && !EditorSceneManager.IsPreviewScene(cena);
    }

    /// <summary>
    /// Número de pais acima do Transform na hierarquia (0 para objetos na raiz).
    /// </summary>
    static int Profundidade(Transform t)
    {
        int n = 0;
        for (Transform p = t.parent; p != null; p = p.parent)
            n++;
        return n;
    }
}
