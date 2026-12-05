using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ponto de acesso global ao monstro (jogador).
/// Usa o padrão Singleton: a instância da cena fica em <see cref="instance"/>, para que outros
/// scripts, como InimigoController, encontrem o jogador sem precisar de referência no Inspector.
/// Deve existir apenas um MonstroManager por cena.
/// </summary>
public class MonstroManager : MonoBehaviour
{

    #region Singleton

    /// <summary>Instância ativa do MonstroManager na cena.</summary>
    public static MonstroManager instance;

    /// <summary>
    /// Registra esta instância. Awake roda antes de qualquer Start, então InimigoController.Start já encontra o valor pronto.
    /// </summary>
    void Awake()
    {
        instance = this;
    }

    #endregion

    /// <summary>GameObject do monstro. Definido no Inspector.</summary>
    public GameObject player;

}
