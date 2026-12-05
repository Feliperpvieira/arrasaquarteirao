using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Controla o menu inicial: mostra o total de estrelas, toca a música de fundo e oferece os métodos
/// chamados pelos botões (jogar, escolher mundo, voltar ao menu, sair e apagar o progresso salvo).
/// </summary>
public class MenuInicial : MonoBehaviour
{
    /// <summary>Texto que mostra o total de estrelas conquistadas no mundo.</summary>
    public TMP_Text txtNumeroEstrelas;

    // Código desativado: campo do texto de depuração usado nas linhas desativadas de Start.
    //public Text totalEstrelasText;

    /// <summary>Preenche o total de estrelas e inicia a música de fundo pelo SoundFXManager.</summary>
    void Start()
    {
        // Código desativado: textos de depuração que listavam as estrelas salvas de cada fase e a fase atual.
        //totalEstrelasText.text = "Fase 0: " + PlayerPrefs.GetInt("W1L0", 0).ToString() + ", Fase 1: " + PlayerPrefs.GetInt("W1L1", 0).ToString() + ", Fase 2: " + PlayerPrefs.GetInt("W1L2", 0).ToString() + ", Fase 3: " + PlayerPrefs.GetInt("W1L3", 0).ToString() + ", Fase SS: " + PlayerPrefs.GetInt("W1L4", 0).ToString();
        //totalEstrelasText.text = "Fase 0: " + PlayerPrefs.GetInt("W1L0", 0).ToString() + ", Fase 1: " + PlayerPrefs.GetInt("W1L1", 0).ToString() + " || Fase atual: " + PlayerPrefs.GetInt("levelAtual-W1").ToString();

        txtNumeroEstrelas.text = LevelSelector.totalEstrelasMundo.ToString(); //Limitação: o valor só é calculado quando o LevelSelector roda na cena do mundo. Ao abrir o jogo, ainda vale 0 até o jogador visitar essa cena. Corrigir no futuro

        SoundFXManager.instance.PlayBGMusic();
    }

    // Vazio: não faz nada a cada frame.
    void Update()
    {

    }

    /// <summary>Carrega a cena "W1", o menu de fases do Mundo 1.</summary>
    public void JogarMundo1()
    {
        SceneManager.LoadScene("W1");
    }

    /// <summary>Carrega a cena "MenuMundos", de seleção de mundos.</summary>
    public void SelecaoMundos()
    {
        SceneManager.LoadScene("MenuMundos");
    }

    /// <summary>Carrega a cena "MenuInicial".</summary>
    public void VaiProMenuInicial()
    {
        SceneManager.LoadScene("MenuInicial");
    }

    /// <summary>Fecha o aplicativo. Não tem efeito no editor da Unity nem em builds WebGL.</summary>
    public void QuitGame()
    {
        Application.Quit();
    }

    /// <summary>
    /// Apaga o progresso salvo no PlayerPrefs (estrelas de todas as fases e fases liberadas, "levelAtual-W#")
    /// e mantém as preferências de som "SFXOff" e "MusicOff", gravadas por SoundOnOff.
    /// </summary>
    public void ResetSave()
    {
        // DeleteAll apaga todas as chaves, inclusive as de som. Por isso o estado delas é guardado antes
        // e regravado depois. Basta regravar com qualquer valor: SoundOnOff e SoundFXManager só verificam se a chave existe.
        bool sfxDesligado = PlayerPrefs.HasKey("SFXOff");
        bool musicaDesligada = PlayerPrefs.HasKey("MusicOff");

        PlayerPrefs.DeleteAll();

        if (sfxDesligado)
        {
            PlayerPrefs.SetInt("SFXOff", 1);
        }
        if (musicaDesligada)
        {
            PlayerPrefs.SetInt("MusicOff", 1);
        }
    }
}
