using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Liga e desliga os efeitos sonoros e a música a partir de dois Toggles da interface (tela de opções/menu).
/// A preferência fica salva no PlayerPrefs por existência de chave: se "SFXOff" ou "MusicOff" existir,
/// aquele som está desligado; se não existir, está ligado. SoundFXManager lê essas mesmas chaves para
/// decidir se toca os efeitos e a música.
/// Os métodos MusicOnOff e SFXOnOff devem ser ligados ao evento On Value Changed de cada Toggle no Inspector.
/// </summary>
public class SoundOnOff : MonoBehaviour
{
    /// <summary>Toggle dos efeitos sonoros (marcado = efeitos ligados).</summary>
    public Toggle sfxToggle;
    /// <summary>Toggle da música de fundo (marcado = música ligada).</summary>
    public Toggle musicToggle;

    /// <summary>
    /// Ao abrir a tela, marca ou desmarca os Toggles conforme as preferências salvas, para que a interface
    /// mostre o estado atual do som.
    /// </summary>
    public void Start()
    {
        if(PlayerPrefs.HasKey("SFXOff") == true)
        {
            sfxToggle.isOn = false;
        }
        else if (PlayerPrefs.HasKey("SFXOff") == false)
        {
            sfxToggle.isOn = true;
        }

        if (PlayerPrefs.HasKey("MusicOff") == true)
        {
            musicToggle.isOn = false;
        }
        else if (PlayerPrefs.HasKey("MusicOff") == false)
        {
            musicToggle.isOn = true;
        }
    }

    /// <summary>
    /// Chamado quando o Toggle de música muda: grava "MusicOff" se ele foi desmarcado ou apaga a chave se
    /// foi marcado, e então pede ao SoundFXManager para tocar ou pausar a música imediatamente.
    /// </summary>
    public void MusicOnOff()
    {
        if (musicToggle.isOn == false)
        {
            PlayerPrefs.SetInt("MusicOff", 1);
        }
        else if (musicToggle.isOn == true)
        {
            PlayerPrefs.DeleteKey("MusicOff");
        }

        SoundFXManager.instance.PlayBGMusic();
    }

    /// <summary>
    /// Chamado quando o Toggle de efeitos muda: grava "SFXOff" se ele foi desmarcado ou apaga a chave se foi
    /// marcado. Não precisa avisar o SoundFXManager, porque ele consulta a chave a cada efeito tocado.
    /// </summary>
    public void SFXOnOff()
    {
        if (sfxToggle.isOn == false)
        {
            PlayerPrefs.SetInt("SFXOff", 1);
        }
        else if (sfxToggle.isOn == true)
        {
            PlayerPrefs.DeleteKey("SFXOff");
        }
    }
}
