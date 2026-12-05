using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Repassa os valores do Joystick virtual para uma variável estática, acessível de qualquer script
/// sem precisar de referência. Entre os scripts deste conjunto, JoystickController.joystickInput só é
/// usado no trecho desativado de MonstroScript, que hoje lê a entrada pelo SimpleInput.
/// </summary>
public class JoystickController : MonoBehaviour
{

    /// <summary>Joystick virtual da tela. Definido no Inspector.</summary>
    public Joystick joystick;

    /// <summary>Eixos atuais do joystick (x = horizontal, y = vertical), de -1 a 1.</summary>
    public static Vector2 joystickInput;//é possível acessar através de JoystickController.joystickInput

    /// <summary>Copia os eixos do joystick a cada frame, se houver um joystick definido.</summary>
    void Update()
    {
        if (joystick)
        {
            joystickInput = new Vector2(joystick.joystickX, joystick.joystickY);
        }
    }
}