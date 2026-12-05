using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controla o menu de pausa e a navegação a partir do Canvas das fases.
/// Pausa e retoma o jogo pela tecla ESC ou pelos botões da interface, e oferece métodos para
/// reiniciar a fase e voltar ao menu do mundo. A pausa funciona zerando Time.timeScale, o mesmo
/// mecanismo que CronometroScript usa nas telas de vitória e derrota.
/// </summary>
public class CanvasFases : MonoBehaviour
{
    /// <summary>
    /// Indica se o jogo está pausado pelo menu de pausa. É static para que outros scripts consultem
    /// sem precisar de referência. Por ser static, o valor não volta a false sozinho quando uma cena é carregada:
    /// restartScene e backToMenu o zeram antes de trocar de cena.
    /// </summary>
    public static bool GameIsPaused = false;

    /// <summary>Botão de pausa visível durante o jogo; fica oculto enquanto o menu de pausa está aberto.</summary>
    [Header("Elementos da tela")]
    public GameObject pauseBotao;

    /// <summary>Painel do menu de pausa.</summary>
    public GameObject pauseMenuUI;

    /// <summary>
    /// Verifica a tecla ESC a cada frame: se o jogo está pausado, retoma; se não está, pausa.
    /// </summary>
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (GameIsPaused)
            {
                Resume();
            }
            else
            {
                if (Time.timeScale != 0f) //Não é bonito mas foi o jeito mais fácil de impedir que o menu de pausa seja acionado pela tecla ESC nas telas de vitória/derrota, pois elas deixam o timescale = 0f (ver CronometroScript.FimDeJogo e Vitoria)
                {
                    Pause();
                }
            }
        }
    }

    /// <summary>
    /// Fecha o menu de pausa, mostra o botão de pausa e volta o tempo do jogo ao normal.
    /// Chamado pela tecla ESC e pelo botão de continuar do menu.
    /// </summary>
    public void Resume()
    {
        pauseBotao.SetActive(true);
        pauseMenuUI.SetActive(false);
        Time.timeScale = 1f;
        GameIsPaused = false;
    }

    /// <summary>
    /// Abre o menu de pausa, esconde o botão de pausa e congela o jogo (Time.timeScale = 0).
    /// Chamado pela tecla ESC e pelo botão de pausa da interface.
    /// </summary>
    public void Pause()
    {
        pauseBotao.SetActive(false);
        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        GameIsPaused = true;
    }


    /// <summary>
    /// Recarrega a cena atual, reiniciando a fase do zero, restaura o tempo do jogo e desmarca a pausa.
    /// Usado nos botões de reiniciar dos menus de pausa, vitória e derrota.
    /// </summary>
    public void restartScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);   //Entre parênteses está o código que pega o nome da fase atual, para sempre reiniciar a fase em que o jogador está
        Time.timeScale = 1f;
        GameIsPaused = false; //Necessário porque GameIsPaused é static e sobrevive à troca de cena: sem isso, a fase recarregada a partir do menu de pausa começa marcada como pausada e o primeiro ESC chama Resume em vez de Pause
    }

    /// <summary>
    /// Restaura o tempo do jogo, desmarca a pausa e carrega a cena "W1", o menu de seleção de fases do Mundo 1.
    /// </summary>
    public void backToMenu()
    {
        Time.timeScale = 1f;
        GameIsPaused = false; //GameIsPaused é static e sobrevive à troca de cena; ver restartScene
        SceneManager.LoadScene("W1");
    }

}
