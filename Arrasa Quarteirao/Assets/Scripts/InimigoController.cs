using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Inteligência dos tanques inimigos.
/// Usa um NavMeshAgent para perseguir o monstro quando ele está dentro do raio de visão
/// (<see cref="lookRadius"/>) e encerra a partida, via CronometroScript.FimDeJogo, quando o tanque encosta nele.
/// O alvo é obtido pelo singleton MonstroManager.
/// </summary>
public class InimigoController : MonoBehaviour {

    /// <summary>Distância máxima, em unidades do mundo, em que o tanque percebe e persegue o monstro.</summary>
    public float lookRadius = 10f;

    /// <summary>Referência ao CronometroScript da fase, usado para mostrar a tela de derrota.</summary>
    public CronometroScript cronometroScript;

    /// <summary>Transform do monstro, perseguido pelo tanque.</summary>
    Transform target;
    /// <summary>Componente que calcula o caminho pela malha de navegação (NavMesh) e move o tanque.</summary>
    NavMeshAgent agent;

    /// <summary>Busca o monstro no MonstroManager e o NavMeshAgent deste objeto.</summary>
    void Start()
    {
        target = MonstroManager.instance.player.transform;
        agent = GetComponent<NavMeshAgent>();
    }

    /// <summary>
    /// A cada frame, se o monstro estiver dentro do raio, define a posição atual dele como destino.
    /// Quando o monstro sai do raio, o destino não é atualizado e o tanque segue até a última posição conhecida.
    /// </summary>
    void Update()
    {
        float distance = Vector3.Distance(target.position, transform.position);

        if (distance <= lookRadius)
        {
            agent.SetDestination(target.position);
        }
    }

    /// <summary>Desenha no editor uma esfera vermelha com o raio de busca quando o inimigo está selecionado.</summary>
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, lookRadius);
    }

    /// <summary>
    /// Encerra a partida quando o tanque colide com um objeto de tag "Player" (o monstro).
    /// Exige Colliders não-trigger nos dois objetos e Rigidbody em pelo menos um deles.
    /// </summary>
    void OnCollisionEnter(Collision col)
    {
        if (col.gameObject.tag.Equals("Player"))
        {
            //Debug.Log("Morreu");
            cronometroScript.FimDeJogo(); //Chama a função de derrota do CronometroScript

        }
    }

}
