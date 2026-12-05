using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;


/// <summary>
/// Controla o tempo de cada fase e decide o fim da partida.
/// Faz a contagem regressiva, atualiza o texto e a barra de progresso, apaga as estrelas conforme o
/// tempo passa e verifica a vitória (pontuação de Pontuacao maior ou igual à meta). Também concentra
/// as telas de fim de jogo: FimDeJogo é chamado quando o tempo acaba ou por InimigoController quando
/// um tanque captura o monstro, e Vitoria grava no PlayerPrefs as estrelas e o progresso que
/// LevelSelector e MostraEstrelasFase leem nos menus.
/// </summary>
public class CronometroScript : MonoBehaviour
{
    // Códigos montados a partir do nome da cena e usados como chaves no PlayerPrefs.
    //[Header("Dados para salvar as estrelas")]
    /// <summary>Código da fase, por exemplo "L0" ou "L12".</summary>
    private string codigoFase;
    /// <summary>Código do mundo, por exemplo "W1".</summary>
    private string codigoMundo;
    /// <summary>Código completo, por exemplo "W1L0": chave do PlayerPrefs que guarda as estrelas da fase.</summary>
    private string codigoMundoFase;

    /// <summary>Tempo total da fase, em segundos. Definido no Inspector e decrementado a cada frame.</summary>
    [Header("Tempo da fase")]
    public float totalTime; //tempo total da fase
    /// <summary>Tempo restante a partir do qual o jogador fica só com 1 estrela (25% do tempo total).</summary>
    float TimeDuasEstrelas;
    /// <summary>Tempo restante a partir do qual o jogador fica com 2 estrelas (55% do tempo total).</summary>
    float TimeTresEstrelas;
    /// <summary>Cópia do tempo total inicial, usada para calcular o preenchimento da barra de progresso.</summary>
    float maximum;

    /// <summary>As 3 estrelas exibidas ao lado do cronômetro durante a fase (índice 0 = 1ª estrela).</summary>
    [Header("Estrelas e Barra de Progresso")]
    public GameObject[] estrelasProgresso;
    /// <summary>Imagem (tipo Filled) que esvazia conforme o tempo passa.</summary>
    public Image barraProgresso;
    /// <summary>Quantidade de estrelas que o jogador ganha se vencer agora (3, 2 ou 1).</summary>
    static int QuantidadeEstrelas;
    /// <summary>As 3 estrelas exibidas no menu de vitória; são apagadas junto com as de progresso.</summary>
    public GameObject[] estrelasVitoria;

    /// <summary>Texto do cronômetro no formato m:ss.</summary>
    [Header("Menus e jogador")]
    public TMP_Text countdownText;
    /// <summary>Menu exibido quando o jogador perde (tempo esgotado ou capturado por um tanque).</summary>
    public GameObject MenuMorte;
    /// <summary>Menu exibido quando o jogador atinge a pontuação da fase.</summary>
    public GameObject MenuVitoria;
    /// <summary>Animator do Canvas de vitória; toca a animação de entrada do menu.</summary>
    public Animator CanvasVitoria;
    /// <summary>Botão de pausa; é escondido nas telas de vitória e derrota.</summary>
    public GameObject botaoPausa;
    /// <summary>Objeto do monstro; é desativado na derrota.</summary>
    public GameObject Jogador;

    // Partes do tempo restante, usadas para montar o texto do cronômetro.
    private float minutes;
    private float seconds;

    /// <summary>
    /// Monta os códigos da fase a partir do nome da cena e calcula os tempos-limite de cada estrela.
    /// </summary>
    void Start()
    {
        string nomeDoArquivo = SceneManager.GetActiveScene().name; //Pega o nome da scene !ATENCAO! USAR SEMPRE O FORMATO: W1-Level 0 para isso funcionar

        // Junta trechos do nome da cena para montar o código usado para salvar o número de estrelas no PlayerPrefs.
        // O caractere 1 é o número do mundo; a partir do caractere 9 vem o número da fase (1 ou 2 dígitos).
        codigoMundo = "W" + nomeDoArquivo[1];
        if (nomeDoArquivo.Length == 10)
        {
            codigoFase = "L" + nomeDoArquivo[9];
        }
        else if (nomeDoArquivo.Length == 11)
        {
            codigoFase = "L" + nomeDoArquivo[9] + nomeDoArquivo[10];
        }
        codigoMundoFase = codigoMundo + codigoFase;
        Debug.Log(codigoMundoFase);

        //Time.timeScale = 1f;
        QuantidadeEstrelas = 3;
        maximum = totalTime; // Iguala o maximum (usado na barra de progresso) ao tempo total, mantendo apenas 1 variável a ser definida no Unity
        TimeTresEstrelas = totalTime - ((totalTime * 45) / 100); //Momento em que se perde a 3ª estrela: quando 45% do tempo já passou
        TimeDuasEstrelas = totalTime - ((totalTime * 75) / 100); //Momento em que se perde a 2ª estrela: quando 75% do tempo já passou
    }

    /// <summary>
    /// A cada frame: desconta o tempo, atualiza cronômetro e barra, apaga estrelas que passaram do
    /// prazo e verifica derrota (tempo zerado) e vitória (meta de pontos atingida).
    /// Quando o jogo está congelado (Time.timeScale = 0), Time.deltaTime é 0 e o tempo não diminui.
    /// </summary>
    public void Update()
    {
        totalTime -= 1 * Time.deltaTime;
        minutes = (int)(totalTime / 60);
        seconds = (int)(totalTime % 60);

        GetCurrentFill();

        countdownText.text = minutes.ToString() + ":" + seconds.ToString("00");

        // Tempo esgotado: apaga a última estrela, mostra a tela de derrota e encerra este frame.
        // O return impede que a checagem de vitória mais abaixo ainda rode neste mesmo frame.
        if (totalTime <= 0)
        {
            totalTime = 0;
            estrelasProgresso[0].SetActive(false);
            estrelasVitoria[0].SetActive(false);
            FimDeJogo();
            return;
        }

        //if's para esconder as estrelas amarelas quando o tempo passa
        if (totalTime <= TimeTresEstrelas)
        {
            estrelasProgresso[2].SetActive(false);
            estrelasVitoria[2].SetActive(false);

            QuantidadeEstrelas = 2;
        }
        if (totalTime <= TimeDuasEstrelas)
        {
            estrelasProgresso[1].SetActive(false);
            estrelasVitoria[1].SetActive(false);
            QuantidadeEstrelas = 1;
        }

        // Vitória: a pontuação atual atingiu a meta definida em Pontuacao.
        if (Pontuacao.score >= Pontuacao.scoreVitoriaStatic)
        {
            Vitoria();
        }
    }

    /// <summary>
    /// Mostra a tela de derrota, desativa o monstro, esconde o botão de pausa, congela o jogo
    /// e desativa este script para que Update pare de rodar.
    /// Chamado quando o tempo acaba e por InimigoController quando um tanque encosta no monstro.
    /// </summary>
    public void FimDeJogo()
    {
        //Debug.Log("Funcao fim de jogo chamada");
        MenuMorte.SetActive(true);
        Jogador.SetActive(false);
        botaoPausa.SetActive(false);
        Time.timeScale = 0f;

        enabled = false; //Sem isso, Update continua rodando na tela de derrota: com o tempo zerado chama FimDeJogo a cada frame, e a checagem de pontos ainda pode chamar Vitoria por cima da derrota
    }

    /// <summary>
    /// Mostra a tela de vitória com animação, congela o jogo, salva o progresso no PlayerPrefs
    /// e desativa este script para que a vitória não seja processada de novo nos frames seguintes.
    /// </summary>
    public void Vitoria()
    {
        MenuVitoria.SetActive(true);
        CanvasVitoria.Play("Base Layer.CanvasVitoria", 0, 0f);
        botaoPausa.SetActive(false);
        Time.timeScale = 0f;

        // Se a fase ainda não tinha estrelas salvas (primeira vitória), libera a próxima fase do mundo.
        // LevelSelector usa "levelAtual-W#" para saber até qual fase os botões ficam liberados.
        if (PlayerPrefs.GetInt(codigoMundoFase) == 0)
        {
            int atual = PlayerPrefs.GetInt("levelAtual-" + codigoMundo);
            atual = atual + 1;
            PlayerPrefs.SetInt("levelAtual-" + codigoMundo, atual);
        }

        // Salva as estrelas só se o resultado atual for melhor que o recorde da fase.
        if (QuantidadeEstrelas > PlayerPrefs.GetInt(codigoMundoFase))
        {
            PlayerPrefs.SetInt(codigoMundoFase, QuantidadeEstrelas);
        }

        enabled = false;
    }

    /// <summary>
    /// Atualiza a barra de progresso ao lado do cronômetro com a fração de tempo que ainda resta (1 = cheia, 0 = vazia).
    /// </summary>
    void GetCurrentFill()
    {
        float fillAmount = (float)totalTime / (float)maximum;
        barraProgresso.fillAmount = fillAmount;
    }
}
