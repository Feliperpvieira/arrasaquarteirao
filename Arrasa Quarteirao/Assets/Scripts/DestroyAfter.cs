using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Destrói automaticamente o objeto em que está, depois de um tempo.
/// Usado em efeitos temporários, como as partículas e os textos de pontos ("+N") criados por
/// PrediosScript e QuarteiraoPontos, para que não se acumulem na cena.
/// </summary>
public class DestroyAfter : MonoBehaviour
{

    /// <summary>Segundos até o objeto ser destruído, contados a partir do Start.</summary>
    public float tempoDestruir = 3f;

    /// <summary>
    /// Agenda a destruição do objeto. A contagem usa o tempo de jogo, então fica parada enquanto
    /// Time.timeScale = 0 (pausa, vitória ou derrota).
    /// </summary>
    void Start()
    {
        Destroy(gameObject, tempoDestruir); //Vai destruir o gameObject que estiver com esse código após tempoDestruir segundos
    }

}
