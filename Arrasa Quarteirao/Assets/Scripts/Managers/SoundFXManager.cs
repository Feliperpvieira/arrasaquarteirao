using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central de áudio da cena: toca efeitos sonoros (SFX) e controla a música de fundo.
/// É um singleton: os outros scripts acessam pela referência estática <see cref="instance"/>
/// (PrediosScript e QuarteiraoPontos chamam PlaySoundFXClip; MenuInicial e SoundOnOff chamam PlayBGMusic).
/// Respeita as preferências de som gravadas por SoundOnOff no PlayerPrefs: a simples existência da
/// chave "SFXOff" desliga os efeitos e a existência de "MusicOff" pausa a música.
/// </summary>
public class SoundFXManager : MonoBehaviour
{
    //Código original de: https://youtu.be/DU7cgVsU2rM

    //Como usar este script em outro script:
    //Crie um campo
    //public AudioClip nomeDoEfeito;

    //e toque o som com
    //SoundFXManager.instance.PlaySoundFXClip(nomeDoEfeito, transform, 1f);
    //Pronto!

    public static SoundFXManager instance; //referência global (singleton) // !!! tenha só 1 SoundFXManager por cena
    /// <summary>
    /// Prefab de um GameObject com AudioSource. Cada efeito sonoro cria uma cópia dele na posição
    /// indicada, toca o clipe e a destrói quando o clipe termina.
    /// </summary>
    [SerializeField] private AudioSource soundFXObject;

    /// <summary>AudioSource da música de fundo da cena (configurado no Inspector).</summary>
    public AudioSource backgroundMusic;

    /// <summary>
    /// Registra esta instância como a referência global, se ainda não houver uma válida.
    /// Roda em Awake para que a referência já exista quando os Start() dos outros scripts forem chamados.
    /// Ao trocar de cena, o gerenciador da cena anterior é destruído e o Unity passa a tratar a
    /// referência antiga como null, então o gerenciador da nova cena assume o lugar.
    /// </summary>
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    /// <summary>Ao iniciar a cena, toca ou pausa a música de fundo conforme a preferência salva.</summary>
    public void Start()
    {
        PlayBGMusic(); //toca ou pausa a música de fundo de acordo com a preferência salva
    }

    /// <summary>
    /// Toca um efeito sonoro uma única vez, a menos que os efeitos estejam desligados (chave "SFXOff").
    /// Cria um AudioSource temporário a partir de <see cref="soundFXObject"/>, para que vários sons
    /// possam tocar ao mesmo tempo sem um interromper o outro.
    /// Se faltar o clipe, o prefab <see cref="soundFXObject"/> ou a posição, não toca nada e retorna sem erro:
    /// o som é opcional e uma exceção aqui interromperia o método que chamou (por exemplo, a pontuação de uma batida).
    /// </summary>
    /// <param name="audioClip">Som a tocar.</param>
    /// <param name="spawnTransform">Objeto em cuja posição o som é criado (só a posição é usada; o som não acompanha o objeto).</param>
    /// <param name="volume">Volume de 0 a 1.</param>
    public void PlaySoundFXClip(AudioClip audioClip, Transform spawnTransform, float volume)
    {
        //Debug.Log("SFXOff:  " + PlayerPrefs.HasKey("SFXOff"));

        //sem clipe, sem prefab de áudio ou sem posição não há o que tocar: sai sem lançar exceção
        if (audioClip == null || soundFXObject == null || spawnTransform == null)
        {
            return;
        }

        if(PlayerPrefs.HasKey("SFXOff") == false)
        {
            //cria a cópia do prefab de áudio na posição do objeto
            AudioSource audioSource = Instantiate(soundFXObject, spawnTransform.position, Quaternion.identity);

            //define o clipe que será tocado
            audioSource.clip = audioClip;

            //define o volume
            audioSource.volume = volume;

            //toca o som
            audioSource.Play();

            //duração do clipe em segundos (lida do parâmetro, já verificado acima)
            float clipLength = audioClip.length;

            //destrói o objeto de áudio quando o som termina de tocar
            Destroy(audioSource.gameObject, clipLength);
        }
        
    }

    /// <summary>
    /// Aplica a preferência de música: toca <see cref="backgroundMusic"/> se não existir a chave "MusicOff"
    /// e pausa se ela existir. Chamada no Start desta cena e sempre que o jogador muda o toggle de música
    /// (SoundOnOff.MusicOnOff).
    /// </summary>
    public void PlayBGMusic()
    {
        if(PlayerPrefs.HasKey("MusicOff") == false)
        {
            backgroundMusic.Play();
        }
        else if (PlayerPrefs.HasKey("MusicOff") == true)
        {
            backgroundMusic.Pause();
        }
    }
}
