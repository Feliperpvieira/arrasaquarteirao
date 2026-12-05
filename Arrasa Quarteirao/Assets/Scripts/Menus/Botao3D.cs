using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Transforma um objeto 3D da cena em um botão clicável.
/// Ao clicar (ou tocar) no objeto, dispara <see cref="interactEvent"/>, que é configurado no Inspector
/// para chamar qualquer método público, como os de MenuInicial, CanvasFases ou AbreUrl.
/// </summary>
[RequireComponent(typeof(Collider))] //OnMouseDown só é chamado em objetos que têm um Collider, por isso ele é exigido
public class Botao3D : MonoBehaviour
{
    /// <summary>Ações executadas quando o objeto é clicado. Configuradas no Inspector.</summary>
    public UnityEvent interactEvent;

    /// <summary>
    /// Chamado pela Unity quando o botão do mouse é pressionado sobre o Collider do objeto.
    /// Em telas de toque, a Unity simula esse evento a partir do toque na tela.
    /// </summary>
    private void OnMouseDown()
    {
        interactEvent.Invoke();
    }
}
