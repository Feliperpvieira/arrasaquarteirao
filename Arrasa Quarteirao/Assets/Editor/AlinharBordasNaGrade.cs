using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Ferramenta de editor que move os objetos selecionados na cena para que as
/// BORDAS deles (e não o pivô) caiam sobre as linhas da grade nos eixos X e Z.
///
/// Uso: selecione um ou mais objetos na Hierarchy ou na Scene e escolha
/// Tools > Alinhar bordas à grade. A operação pode ser desfeita com Ctrl+Z.
///
/// Regras de funcionamento:
/// - Só move (não reescala nem gira) e só nos eixos X e Z; a altura (Y) não muda.
/// - A caixa do objeto é a união dos bounds, em coordenadas de mundo, de todos os
///   MeshRenderer e SkinnedMeshRenderer ativos e habilitados dele e dos filhos.
///   Sem nenhum renderer, usa os colisores sólidos (não-gatilho). Colisores de
///   gatilho nunca contam, porque os gatilhos de dano dos prédios são maiores
///   que a construção.
/// - Em cada eixo, escolhe o menor deslocamento entre "levar a borda mínima à
///   linha mais próxima" e "levar a borda máxima à linha mais próxima". Quando a
///   medida do objeto é múltipla da grade, as duas bordas ficam alinhadas; quando
///   não é, só a borda mais próxima encaixa e um aviso aparece no Console.
/// - Os bounds são caixas alinhadas aos eixos do mundo: um objeto girado em ângulo
///   que não seja múltiplo de 90° é medido pela caixa que o envolve.
/// - A grade começa no 0 do mundo e tem o tamanho definido em TamanhoDaGrade.
/// </summary>
public static class AlinharBordasNaGrade
{
    /// <summary>
    /// Tamanho de uma célula da grade, em unidades de mundo, igual para X e Z.
    /// Deve ser o mesmo valor da janela Grid Snapping da Scene. O Unity 2021.3 não
    /// expõe esse valor por uma API pública, por isso ele fica fixo aqui; altere
    /// esta linha se mudar a grade do editor.
    /// </summary>
    public const float TamanhoDaGrade = 1f;

    /// <summary>
    /// Margem para erros de arredondamento de ponto flutuante (por exemplo,
    /// 1.9999998 em vez de 2 em filhos de pais escalados). Diferenças menores que
    /// isto são tratadas como zero.
    /// </summary>
    public const float Tolerancia = 0.001f;

    const string NomeDoMenu = "Tools/Alinhar bordas à grade";

    /// <summary>
    /// Filtro de seleção: só objetos de cena editáveis (exclui assets de prefab da
    /// janela Project) e só os de nível mais alto, para que um filho de um objeto
    /// também selecionado não seja movido duas vezes.
    /// </summary>
    const SelectionMode FiltroDeSelecao =
        SelectionMode.TopLevel | SelectionMode.ExcludePrefab | SelectionMode.Editable;

    /// <summary>
    /// Executa o alinhamento em todos os objetos selecionados, como uma única
    /// operação de Undo.
    /// </summary>
    [MenuItem(NomeDoMenu)]
    static void AlinharSelecionados()
    {
        Object[] selecionados = Selection.GetFiltered(typeof(Transform), FiltroDeSelecao);

        // Garante que os bounds dos colisores (usados quando não há renderer)
        // reflitam a posição atual dos objetos no editor.
        Physics.SyncTransforms();

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Alinhar bordas à grade");
        int grupoDeUndo = Undo.GetCurrentGroup();

        int movidos = 0;
        foreach (Object item in selecionados)
        {
            Transform t = item as Transform;
            if (t != null && AlinharObjeto(t))
                movidos++;
        }

        Undo.CollapseUndoOperations(grupoDeUndo);
        Debug.Log("Alinhar bordas à grade: " + movidos + " de " + selecionados.Length +
                  " objeto(s) movido(s).");
    }

    /// <summary>
    /// Deixa o item de menu desabilitado (cinza) quando não há objeto de cena
    /// selecionado.
    /// </summary>
    [MenuItem(NomeDoMenu, true)]
    static bool ValidarAlinharSelecionados()
    {
        return Selection.GetFiltered(typeof(Transform), FiltroDeSelecao).Length > 0;
    }

    /// <summary>
    /// Calcula e aplica o deslocamento de um objeto. Registra o Transform no Undo,
    /// grava a alteração como override quando o objeto é instância de prefab e
    /// marca a cena como modificada. Retorna true se o objeto foi movido.
    /// Também é usado pelo alinhamento automático (AlinhamentoAutomaticoNaGrade);
    /// quem chama é responsável por abrir o grupo de Undo e por chamar
    /// Physics.SyncTransforms antes, para que os bounds dos colisores estejam
    /// atualizados.
    /// </summary>
    public static bool AlinharObjeto(Transform t)
    {
        Bounds caixa;
        if (!TentarObterBounds(t, out caixa))
        {
            Debug.LogWarning("Alinhar bordas: \"" + t.name + "\" não tem MeshRenderer, " +
                             "SkinnedMeshRenderer nem colisor sólido ativo; objeto ignorado.", t);
            return false;
        }

        AvisarSeNaoForMultiplo(t, "largura (X)", caixa.size.x);
        AvisarSeNaoForMultiplo(t, "profundidade (Z)", caixa.size.z);

        float dx = CalcularDeslocamento(caixa.min.x, caixa.max.x, TamanhoDaGrade);
        float dz = CalcularDeslocamento(caixa.min.z, caixa.max.z, TamanhoDaGrade);
        if (dx == 0f && dz == 0f)
            return false;

        Undo.RecordObject(t, "Alinhar bordas à grade");
        // Deslocamento em coordenadas de mundo: funciona igual para objetos soltos
        // e para filhos de pais escalados ou girados.
        t.position += new Vector3(dx, 0f, dz);

        if (PrefabUtility.IsPartOfPrefabInstance(t))
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);

        // Cenas de prévia (modo de edição de prefab) são salvas pelo próprio
        // Prefab Mode e não aceitam MarkSceneDirty.
        if (!EditorSceneManager.IsPreviewScene(t.gameObject.scene))
            EditorSceneManager.MarkSceneDirty(t.gameObject.scene);

        return true;
    }

    /// <summary>
    /// Monta a caixa do objeto em coordenadas de mundo. Primeiro une os bounds de
    /// todos os MeshRenderer e SkinnedMeshRenderer habilitados em objetos ativos
    /// (o próprio e os filhos); outros renderers, como ParticleSystemRenderer e
    /// LineRenderer, ficam de fora. Se nenhum for encontrado, une os bounds dos
    /// colisores habilitados que não são gatilho. Retorna false se não achar nada.
    /// </summary>
    public static bool TentarObterBounds(Transform raiz, out Bounds caixa)
    {
        caixa = new Bounds();
        bool encontrou = false;

        // includeInactive = false: ignora objetos desativados na hierarquia.
        foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(false))
        {
            if (!r.enabled) continue;
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
            Acumular(ref caixa, ref encontrou, r.bounds);
        }
        if (encontrou)
            return true;

        foreach (Collider c in raiz.GetComponentsInChildren<Collider>(false))
        {
            if (!c.enabled || c.isTrigger) continue;
            Acumular(ref caixa, ref encontrou, c.bounds);
        }
        return encontrou;
    }

    /// <summary>
    /// Adiciona uma caixa à união. A primeira caixa substitui o valor inicial, para
    /// que a origem (0,0,0) não seja incluída por engano.
    /// </summary>
    static void Acumular(ref Bounds caixa, ref bool encontrou, Bounds nova)
    {
        if (encontrou)
        {
            caixa.Encapsulate(nova);
        }
        else
        {
            caixa = nova;
            encontrou = true;
        }
    }

    /// <summary>
    /// Retorna o deslocamento, em um eixo, que encaixa na grade a borda que está
    /// mais perto de uma linha. Compara o ajuste da borda mínima com o da borda
    /// máxima e devolve o de menor módulo. Em empate (por exemplo, objeto de 1x1
    /// centrado num número inteiro, com as duas bordas a meia célula das linhas),
    /// move no sentido positivo do eixo, para que objetos iguais se comportem
    /// sempre do mesmo jeito. Valores abaixo da Tolerancia viram zero.
    /// </summary>
    public static float CalcularDeslocamento(float min, float max, float grade)
    {
        float ajusteMin = AjusteParaLinhaMaisProxima(min, grade);
        float ajusteMax = AjusteParaLinhaMaisProxima(max, grade);

        float escolhido;
        float diferenca = Mathf.Abs(ajusteMin) - Mathf.Abs(ajusteMax);
        if (Mathf.Abs(diferenca) <= Tolerancia)
            escolhido = Mathf.Max(ajusteMin, ajusteMax);
        else
            escolhido = diferenca < 0f ? ajusteMin : ajusteMax;

        return Mathf.Abs(escolhido) <= Tolerancia ? 0f : escolhido;
    }

    /// <summary>
    /// Distância com sinal de um valor até a linha de grade mais próxima. Na
    /// metade exata entre duas linhas, escolhe a linha de cima (resultado
    /// positivo), inclusive com pequenos erros de ponto flutuante.
    /// </summary>
    static float AjusteParaLinhaMaisProxima(float valor, float grade)
    {
        float linha = Mathf.Floor(valor / grade + 0.5f + Tolerancia) * grade;
        return linha - valor;
    }

    /// <summary>
    /// Escreve um aviso no Console quando a medida do objeto num eixo não é
    /// múltipla da grade, porque nesse caso só uma das duas bordas fica alinhada.
    /// </summary>
    static void AvisarSeNaoForMultiplo(Transform t, string eixo, float medida)
    {
        float celulas = medida / TamanhoDaGrade;
        if (Mathf.Abs(celulas - Mathf.Round(celulas)) > Tolerancia)
        {
            Debug.LogWarning("Alinhar bordas: a " + eixo + " de \"" + t.name + "\" é " +
                             medida.ToString("0.###") + ", que não é múltipla da grade (" +
                             TamanhoDaGrade + "). Só a borda mais próxima de uma linha ficará alinhada.", t);
        }
    }
}
