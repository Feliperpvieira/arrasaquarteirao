using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Faz a câmera seguir o monstro (jogador) mantendo a mesma distância relativa que ela tinha no início da fase.
/// A posição resultante é limitada a um retângulo nos eixos X e Z, para que a câmera não mostre áreas
/// fora do mapa quando o monstro chega perto das bordas.
/// </summary>
public class CameraFollow : MonoBehaviour
{

    /// <summary>Transform do objeto seguido (o monstro). Definido no Inspector.</summary>
    public Transform PlayerTransform;

    /// <summary>Diferença entre a posição da câmera e a do jogador, calculada uma vez em Start.</summary>
    private Vector3 _cameraOffset;

    /// <summary>Limites da posição da câmera no eixo Z (vertical na tela, já que a câmera olha o mapa de cima).</summary>
    [Header("Distância vertical")]
    public float zMax;
    public float zMin;

    /// <summary>Limites da posição da câmera no eixo X (horizontal na tela).</summary>
    [Header("Distância horizontal")]
    public float xMax;
    public float xMin;

    // Código desativado: fator de suavização usado pela versão com Slerp no fim de LateUpdate.
    //[Range(0.01f, 1.0f)]
    //public float SmoothFactor = 0.5f;

    /// <summary>
    /// Guarda a distância inicial entre câmera e jogador. Por isso, a posição da câmera na cena
    /// (no editor) define o enquadramento usado durante toda a fase.
    /// </summary>
    void Start()
    {
        _cameraOffset = transform.position - PlayerTransform.position;
    }

    /// <summary>
    /// Reposiciona a câmera a cada frame. Usa LateUpdate para rodar depois que o monstro já se moveu no Update,
    /// evitando que a câmera fique um frame atrasada.
    /// </summary>
    void LateUpdate()
    {

        // Posição desejada: a do jogador somada ao deslocamento original.
        Vector3 pos = PlayerTransform.position + _cameraOffset;

        // Limita a posição aos valores mínimos e máximos definidos no Inspector.
        pos.z = Mathf.Clamp(pos.z, zMin, zMax);
        //Debug.Log(pos.z);

        pos.x = Mathf.Clamp(pos.x, xMin, xMax);
        transform.position = pos;



        // Código desativado: movimento suavizado da câmera com Slerp, sem os limites de X e Z.
        //Vector3 newPos = PlayerTransform.position + _cameraOffset;

        //transform.position = Vector3.Slerp(transform.position, newPos, SmoothFactor);

    }
}
