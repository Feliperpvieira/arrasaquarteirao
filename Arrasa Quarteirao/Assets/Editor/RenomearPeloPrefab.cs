using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Ferramenta de editor que renomeia os objetos selecionados na cena com o nome
/// atual do arquivo de prefab de onde eles vieram.
///
/// Por que existe: o Unity copia o nome do prefab para a instância só no momento
/// em que ela é colocada na cena. Depois disso o nome da instância é um valor
/// próprio dela, então renomear o arquivo na janela Project não muda as
/// instâncias que já estão na cena.
///
/// Uso: selecione um ou mais objetos na Hierarchy ou na Scene e escolha
/// Tools > Renomear pelo nome do prefab. A operação pode ser desfeita com Ctrl+Z.
///
/// Regras de funcionamento:
/// - Só renomeia objetos que são a raiz de uma instância de prefab (o objeto
///   com o ícone de cubo azul na Hierarchy). Objetos comuns e filhos internos de
///   um prefab são ignorados, mesmo que estejam selecionados.
/// - O nome usado é o do arquivo .prefab (sem a extensão) do prefab mais próximo
///   do objeto. Para uma instância de Prefab Variant, é o nome do arquivo da
///   variante, não o do prefab base.
/// - Só o nome base muda: um sufixo de numeração no fim do nome atual, como
///   " (3)", é mantido como está, sem renumerar. Exemplo: "Casa Antiga (3)" vira
///   "Casa Nova (3)", e "Casa Antiga" vira "Casa Nova".
/// - Instâncias cujo arquivo de prefab foi apagado (aparecem em vermelho na
///   Hierarchy) são ignoradas, porque não há nome de origem para ler.
/// </summary>
public static class RenomearPeloPrefab
{
    const string NomeDoMenu = "Tools/Renomear pelo nome do prefab";

    /// <summary>
    /// Reconhece o sufixo de numeração que o Unity põe em cópias de objetos:
    /// um espaço seguido de um número entre parênteses, no fim do nome.
    /// </summary>
    static readonly Regex SufixoDeNumeracao = new Regex(@" \(\d+\)$");

    /// <summary>
    /// Filtro de seleção: só objetos de cena editáveis, excluindo os assets de
    /// prefab selecionados na janela Project. Filhos de objetos selecionados não
    /// são incluídos automaticamente: só conta o que foi selecionado.
    /// </summary>
    const SelectionMode FiltroDeSelecao = SelectionMode.ExcludePrefab | SelectionMode.Editable;

    /// <summary>
    /// Renomeia todos os objetos selecionados, como uma única operação de Undo,
    /// e informa no Console quantos foram alterados.
    /// </summary>
    [MenuItem(NomeDoMenu)]
    static void RenomearSelecionados()
    {
        Object[] selecionados = Selection.GetFiltered(typeof(GameObject), FiltroDeSelecao);

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Renomear pelo nome do prefab");
        int grupoDeUndo = Undo.GetCurrentGroup();

        int renomeados = 0;
        int ignorados = 0;
        foreach (Object item in selecionados)
        {
            GameObject objeto = item as GameObject;
            if (objeto == null)
                continue;

            string nomeDoPrefab;
            if (!TentarObterNomeDoPrefab(objeto, out nomeDoPrefab))
            {
                ignorados++;
                continue;
            }

            string novoNome = nomeDoPrefab + SufixoDeNumeracao.Match(objeto.name).Value;
            if (objeto.name == novoNome)
                continue;

            Undo.RecordObject(objeto, "Renomear pelo nome do prefab");
            objeto.name = novoNome;
            // Em instâncias de prefab aninhadas, o nome passa a ser um override da
            // instância de fora; sem esta chamada o Unity pode não salvá-lo.
            PrefabUtility.RecordPrefabInstancePropertyModifications(objeto);
            EditorSceneManager.MarkSceneDirty(objeto.scene);
            renomeados++;
        }

        Undo.CollapseUndoOperations(grupoDeUndo);
        Debug.Log("Renomear pelo nome do prefab: " + renomeados + " objeto(s) renomeado(s), " +
                  ignorados + " ignorado(s) (não são raiz de instância de prefab ou o arquivo do prefab não existe mais).");
    }

    /// <summary>
    /// Deixa o item de menu desabilitado (cinza) quando nenhum objeto selecionado
    /// é raiz de uma instância de prefab.
    /// </summary>
    [MenuItem(NomeDoMenu, true)]
    static bool ValidarRenomearSelecionados()
    {
        foreach (Object item in Selection.GetFiltered(typeof(GameObject), FiltroDeSelecao))
        {
            GameObject objeto = item as GameObject;
            string nome;
            if (objeto != null && TentarObterNomeDoPrefab(objeto, out nome))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Devolve em nomeDoPrefab o nome do arquivo do prefab de origem do objeto.
    /// Retorna false quando o objeto não é raiz de instância de prefab ou quando
    /// o arquivo de origem não existe mais.
    /// </summary>
    static bool TentarObterNomeDoPrefab(GameObject objeto, out string nomeDoPrefab)
    {
        nomeDoPrefab = null;

        // IsAnyPrefabInstanceRoot é verdadeiro tanto para instâncias soltas na
        // cena quanto para prefabs aninhados dentro de outra instância.
        if (!PrefabUtility.IsAnyPrefabInstanceRoot(objeto))
            return false;

        // O nome vem do caminho do arquivo, e não do nome do GameObject dentro do
        // asset, para refletir exatamente o nome visto na janela Project.
        string caminho = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(objeto);
        if (string.IsNullOrEmpty(caminho))
            return false;

        nomeDoPrefab = Path.GetFileNameWithoutExtension(caminho);
        return !string.IsNullOrEmpty(nomeDoPrefab);
    }
}
