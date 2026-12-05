using UnityEngine;
using System.Collections;

/// <summary>
/// Abre um endereço da web no navegador padrão do dispositivo.
/// Feito para ser ligado ao evento OnClick de um botão de UI (ou ao interactEvent de um Botao3D),
/// por exemplo para links de créditos ou redes sociais nos menus.
/// </summary>
public class AbreUrl : MonoBehaviour
{
    /// <summary>Endereço completo a ser aberto (incluindo "https://"). Definido no Inspector.</summary>
    public string url;

    /// <summary>
    /// Abre <see cref="url"/> com Application.OpenURL: no celular e no computador, abre o navegador padrão.
    /// </summary>
    public void OpenURL()
    {
        Application.OpenURL(url);
    }

}
