using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Mostra na Scene view, no modo Edit, quantos pontos é possível fazer na fase aberta:
/// - sobre cada quarteirão (QuarteiraoPontos), o total daquele quarteirão;
/// - no canto inferior esquerdo da Scene view, o total da fase.
/// Os números são recalculados a cada redesenho da Scene view, e ela é redesenhada sempre que um objeto da cena
/// é criado, movido, apagado ou tem um campo alterado no Inspector. Por isso acompanham a montagem do mapa sem
/// precisar dar Play. É código só de editor (pasta Editor): não entra na build e não muda nada no jogo.
///
/// Regras de pontuação usadas, as mesmas do jogo:
/// - Cada golpe num prédio vivo vale 1 ponto (MonstroScript.OnTriggerEnter). O número de golpes para derrubar um
///   prédio é obtido repetindo a conta de PrediosScript.TakeDamage: a vida começa em health e perde
///   MonstroScript.damage a cada golpe, até chegar a zero ou menos.
/// - Ao ser derrubado, o prédio soma o próprio bonusScore.
/// - Quando todos os prédios de um quarteirão caem, ele soma o bônus calculado por QuarteiraoPontos.CalcularBonus.
///
/// CalcularBonus e CalcularCentro são privados em QuarteiraoPontos e são chamados aqui por reflection, para usar a
/// mesma fórmula do bônus e a mesma posição do texto "+N" do jogo sem copiá-las. Se um desses métodos for renomeado,
/// removido ou mudar de parâmetros, a Scene view mostra um aviso no lugar dos números.
///
/// O total parte do princípio de que o monstro consegue alcançar todos os prédios da cena.
/// Só conta o que o jogo consegue pontuar:
/// - prédios desativados na Hierarchy não recebem golpes e ficam de fora;
/// - o bônus de um quarteirão só conta se o componente QuarteiraoPontos estiver ligado e nenhum prédio dele estiver
///   desativado, porque um prédio desativado nunca é destruído e o bônus nunca seria liberado.
/// Os números ficam escondidos durante o Play, no modo de edição de prefab e quando o botão Gizmos da Scene view
/// está desligado.
/// </summary>
[InitializeOnLoad]
public static class PontosDaFaseNoEditor
{
    /// <summary>
    /// Limite de repetições na contagem de golpes. Acima dele (vida enorme ou dano minúsculo), o número de golpes é
    /// estimado por divisão, para a contagem não travar o editor.
    /// </summary>
    const int LimiteDeGolpesContados = 100000;

    const BindingFlags MetodoPrivadoDeInstancia = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>QuarteiraoPontos.CalcularBonus(): int. Nulo se o método não existir com essa assinatura.</summary>
    static readonly MethodInfo calcularBonus = BuscarMetodo("CalcularBonus", typeof(int));
    /// <summary>QuarteiraoPontos.CalcularCentro(): Vector3. Nulo se o método não existir com essa assinatura.</summary>
    static readonly MethodInfo calcularCentro = BuscarMetodo("CalcularCentro", typeof(Vector3));

    static GUIStyle estilo; //Texto branco em negrito sobre fundo preto quase opaco, legível sobre qualquer cor da cena
    static Texture2D fundo; //Textura 1x1 usada como fundo do texto

    /// <summary>Registra o desenho na Scene view e os eventos que pedem redesenho quando a cena muda.</summary>
    static PontosDaFaseNoEditor()
    {
        SceneView.duringSceneGui += DesenharNaScene;
        ObjectChangeEvents.changesPublished += AoMudarObjetos;
        EditorApplication.hierarchyChanged += SceneView.RepaintAll;
    }

    /// <summary>
    /// Pede redesenho da Scene view quando algo da cena muda, inclusive campos alterados no Inspector
    /// (vida, bônus, dano do monstro, multiplicador), que sozinhos não redesenham a Scene view.
    /// </summary>
    static void AoMudarObjetos(ref ObjectChangeEventStream stream)
    {
        SceneView.RepaintAll();
    }

    /// <summary>
    /// Procura em QuarteiraoPontos um método privado de instância, sem parâmetros, com o nome e o tipo de retorno
    /// esperados. Devolve nulo se não encontrar, para o aviso ser mostrado na Scene view em vez de uma exceção.
    /// </summary>
    static MethodInfo BuscarMetodo(string nome, System.Type retorno)
    {
        MethodInfo metodo = typeof(QuarteiraoPontos).GetMethod(nome, MetodoPrivadoDeInstancia, null, System.Type.EmptyTypes, null);
        return metodo != null && metodo.ReturnType == retorno ? metodo : null;
    }

    /// <summary>
    /// Quantos golpes de dano <paramref name="dano"/> derrubam um prédio com vida inicial <paramref name="vidaInicial"/>.
    /// Repete a subtração de PrediosScript.TakeDamage, que é feita em float, para dar o mesmo resultado do jogo
    /// inclusive em valores com casas decimais. O primeiro golpe sempre conta, porque o prédio começa vivo mesmo com
    /// vida zero ou negativa. <paramref name="dano"/> precisa ser maior que zero.
    /// </summary>
    public static int GolpesParaDerrubar(float vidaInicial, float dano)
    {
        if (vidaInicial / dano > LimiteDeGolpesContados)
        {
            return Mathf.CeilToInt(vidaInicial / dano);
        }

        float vida = vidaInicial;
        int golpes = 0;
        do
        {
            vida -= dano;
            golpes++;
        } while (vida > 0);
        return golpes;
    }

    /// <summary>Pontos de um prédio: 1 por golpe até derrubá-lo, mais o bonusScore dele.</summary>
    public static int PontosDoPredio(PrediosScript predio, float dano)
    {
        return GolpesParaDerrubar(predio.health, dano) + predio.bonusScore;
    }

    /// <summary>
    /// Indica se o jogo consegue liberar o bônus deste quarteirão: o componente precisa estar ligado (o bônus sai no
    /// Update dele) e todos os prédios dele precisam estar ativos, porque QuarteiraoPontos espera todos sumirem.
    /// </summary>
    public static bool BonusAlcancavel(QuarteiraoPontos quarteirao, PrediosScript[] prediosDoQuarteirao)
    {
        if (!quarteirao.enabled)
        {
            return false;
        }
        foreach (PrediosScript predio in prediosDoQuarteirao)
        {
            if (!predio.gameObject.activeInHierarchy)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Desenha os números na Scene view. Só trabalha no evento Repaint, que é quando o texto é de fato desenhado,
    /// para não refazer as contas nos outros eventos da Scene view (mouse, teclado, layout).
    /// </summary>
    static void DesenharNaScene(SceneView sceneView)
    {
        if (Event.current.type != EventType.Repaint
            || EditorApplication.isPlayingOrWillChangePlaymode //Durante o Play os prédios vão sumindo e o total deixaria de ser o da fase
            || PrefabStageUtility.GetCurrentPrefabStage() != null //No modo de prefab a cena da fase não está sendo mostrada
            || !sceneView.drawGizmos) //Respeita o botão Gizmos da Scene view para esconder os números
        {
            return;
        }

        PrepararEstilo();

        if (calcularBonus == null || calcularCentro == null)
        {
            DesenharNoCanto(sceneView, "Pontos da fase: QuarteiraoPontos precisa ter os métodos privados int CalcularBonus() e Vector3 CalcularCentro(), sem parâmetros");
            return;
        }

        MonstroScript monstro = Object.FindObjectOfType<MonstroScript>();
        if (monstro == null)
        {
            DesenharNoCanto(sceneView, "Pontos da fase: adicione um MonstroScript ativo à cena para calcular os golpes");
            return;
        }
        float dano = monstro.damage;
        if (dano <= 0f)
        {
            DesenharNoCanto(sceneView, "Pontos da fase: o damage do MonstroScript precisa ser maior que 0");
            return;
        }

        // Total da fase: cada prédio ativo é contado uma vez, mesmo que esteja fora de qualquer quarteirão.
        int totalDaFase = 0;
        foreach (PrediosScript predio in Object.FindObjectsOfType<PrediosScript>())
        {
            totalDaFase += PontosDoPredio(predio, dano);
        }

        // Cada quarteirão ativo: soma dos seus prédios ativos mais o bônus, quando o jogo consegue liberá-lo.
        foreach (QuarteiraoPontos quarteirao in Object.FindObjectsOfType<QuarteiraoPontos>())
        {
            PrediosScript[] predios = quarteirao.GetComponentsInChildren<PrediosScript>(true); //Mesma busca de QuarteiraoPontos, com desativados
            int totalDoQuarteirao = 0;
            foreach (PrediosScript predio in predios)
            {
                if (predio.gameObject.activeInHierarchy)
                {
                    totalDoQuarteirao += PontosDoPredio(predio, dano);
                }
            }

            string texto;
            if (BonusAlcancavel(quarteirao, predios))
            {
                int bonus = (int)calcularBonus.Invoke(quarteirao, null);
                totalDoQuarteirao += bonus;
                totalDaFase += bonus;
                texto = totalDoQuarteirao + " pontos";
            }
            else
            {
                texto = totalDoQuarteirao + " pontos\nsem bônus: prédio ou componente desativado";
            }

            Handles.Label((Vector3)calcularCentro.Invoke(quarteirao, null), texto, estilo);
        }

        DesenharNoCanto(sceneView, "Pontos possíveis na fase: " + totalDaFase);
    }

    /// <summary>Desenha um texto fixo no canto inferior esquerdo da Scene view, sem depender da câmera.</summary>
    static void DesenharNoCanto(SceneView sceneView, string texto)
    {
        GUIContent conteudo = new GUIContent(texto);
        Vector2 tamanho = estilo.CalcSize(conteudo);
        float alturaDaVista = sceneView.camera.pixelRect.height / EditorGUIUtility.pixelsPerPoint; //pixelRect está em pixels de tela; a GUI usa pontos

        Handles.BeginGUI();
        GUI.Label(new Rect(10f, alturaDaVista - tamanho.y - 10f, tamanho.x, tamanho.y), conteudo, estilo);
        Handles.EndGUI();
    }

    /// <summary>
    /// Cria o estilo do texto na primeira vez e sempre que a textura de fundo deixa de existir (o Unity a descarta
    /// ao recompilar scripts ou trocar de cena). Branco sobre preto com 85% de opacidade mantém contraste acima de
    /// 4,5:1 (WCAG) mesmo sobre áreas brancas da cena; 14 pt em negrito para leitura confortável.
    /// </summary>
    static void PrepararEstilo()
    {
        if (estilo != null && fundo != null)
        {
            return;
        }

        fundo = new Texture2D(1, 1);
        fundo.hideFlags = HideFlags.HideAndDontSave; //Não é salva na cena nem listada como objeto da cena
        fundo.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.85f));
        fundo.Apply();

        estilo = new GUIStyle(EditorStyles.boldLabel);
        estilo.fontSize = 14;
        estilo.alignment = TextAnchor.MiddleCenter;
        estilo.padding = new RectOffset(8, 8, 4, 4);
        estilo.normal.textColor = Color.white;
        estilo.normal.background = fundo;
    }
}
