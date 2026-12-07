using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Inteligência dos tanques inimigos.
/// O tanque anda em grade pela malha de ruas do GridMap, de cruzamento em cruzamento. Em cada cruzamento,
/// se o monstro estiver dentro do raio de visão (<see cref="lookRadius"/>), escolhe o próximo trecho do caminho
/// mais curto até o cruzamento mais próximo do monstro. A partida termina, via CronometroScript.FimDeJogo,
/// quando o tanque chega a <see cref="captureDistance"/> do monstro.
/// O alvo é obtido pelo singleton MonstroManager.
/// </summary>
public class InimigoController : MonoBehaviour {

    /// <summary>Distância máxima, em unidades do mundo, em que o tanque percebe e persegue o monstro.</summary>
    public float lookRadius = 10f;

    /// <summary>Velocidade do tanque, em unidades por segundo ao longo dos trechos de rua.</summary>
    public float speed;

    /// <summary>
    /// Distância, medida só no plano XZ, entre o centro do tanque e o do monstro em que o monstro é capturado.
    /// </summary>
    public float captureDistance = 2.4f;

    /// <summary>Referência ao CronometroScript da fase, usado para mostrar a tela de derrota.</summary>
    public CronometroScript cronometroScript;

    /// <summary>Transform do monstro, perseguido pelo tanque.</summary>
    Transform target;

    // Estado do movimento na malha.
    // Parado em um cruzamento: noAtual é esse cruzamento e noDestino é -1.
    // Andando em um trecho: noAtual é o cruzamento de onde saiu e noDestino é o cruzamento para onde vai.
    int noAtual = -1;
    int noDestino = -1;

    /// <summary>Impede que FimDeJogo seja chamado mais de uma vez pelo mesmo tanque.</summary>
    bool capturou = false;

    /// <summary>
    /// Busca o monstro no MonstroManager e coloca o tanque no cruzamento livre mais próximo,
    /// mantendo a altura (Y) que ele tem na cena.
    /// </summary>
    void Start()
    {
        target = MonstroManager.instance.player.transform;

        noAtual = GridMap.instance.NoMaisProximo(transform.position);
        if (noAtual != -1)
        {
            transform.position = GridMap.instance.PosicaoDoNo(noAtual, transform.position.y);
        }
    }

    /// <summary>
    /// A cada frame: testa a captura e anda pela malha, no máximo speed * Time.deltaTime unidades.
    /// O tanque só escolhe direção quando está em um cruzamento, então não inverte no meio de um trecho.
    /// Com o monstro fora do raio de visão, termina o trecho em que está e para no cruzamento seguinte.
    /// O Rigidbody do tanque é cinemático, então mover pelo Transform não sofre interferência da física.
    /// </summary>
    void Update()
    {
        if (capturou || noAtual == -1)
        {
            return;
        }

        // Captura: compara só X e Z, porque monstro e tanque ficam em alturas diferentes.
        Vector3 diferenca = target.position - transform.position;
        diferenca.y = 0f;
        if (diferenca.magnitude <= captureDistance)
        {
            capturou = true;
            //Debug.Log("Morreu");
            cronometroScript.FimDeJogo(); //Chama a função de derrota do CronometroScript
            return;
        }

        GridMap mapa = GridMap.instance;
        Vector3 posicao = transform.position;
        float restante = speed * Time.deltaTime;

        // O limite de voltas protege contra laço infinito caso dois cruzamentos fiquem na mesma posição.
        for (int volta = 0; volta < 8 && restante > 0f; volta++)
        {
            if (noDestino == -1)
            {
                // Em um cruzamento: decide o próximo trecho só se o monstro estiver dentro do raio.
                float distance = Vector3.Distance(target.position, posicao);
                if (distance > lookRadius)
                {
                    break;
                }

                int noDoMonstro = mapa.NoMaisProximo(target.position);
                Direcao passo = mapa.ProximoPasso(noAtual, noDoMonstro);
                if (passo == Direcao.Nenhuma)
                {
                    // Já está no cruzamento do monstro ou não existe caminho até ele: espera parado.
                    break;
                }

                noDestino = mapa.Vizinho(noAtual, passo);
                // Vira o tanque de uma vez para a direção do novo trecho.
                transform.rotation = Quaternion.LookRotation(GridMap.ParaVetor(passo), Vector3.up);
            }

            Vector3 alvo = mapa.PosicaoDoNo(noDestino, posicao.y);
            float distancia = Vector3.Distance(posicao, alvo);

            if (restante < distancia)
            {
                posicao = Vector3.MoveTowards(posicao, alvo, restante);
                restante = 0f;
            }
            else
            {
                // Chegou ao cruzamento: a próxima volta do laço decide o trecho seguinte ou para.
                posicao = alvo;
                restante -= distancia;
                noAtual = noDestino;
                noDestino = -1;
            }
        }

        transform.position = posicao;
    }

    /// <summary>Desenha no editor uma esfera vermelha com o raio de busca quando o inimigo está selecionado.</summary>
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, lookRadius);
    }

}
