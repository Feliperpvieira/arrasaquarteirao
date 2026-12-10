using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Movimento e ataque do monstro (jogador).
/// Lê a entrada do teclado ou do joystick virtual pelo SimpleInput e move o monstro em grade, no estilo PacMan:
/// ele anda só pela linha central das ruas definidas no GridMap, de cruzamento em cruzamento, em uma das quatro
/// direções. Também gira o modelo na direção do movimento e, ao encostar em um prédio, causa dano
/// (PrediosScript.TakeDamage) e soma 1 ponto em Pontuacao.
/// O Rigidbody fica cinemático: a física não empurra o monstro, e as paredes são as próprias regras da malha.
/// </summary>
public class MonstroScript : MonoBehaviour
{

    /// <summary>Rigidbody do monstro. Preenchido automaticamente em Start.</summary>
    public Rigidbody rb;

    /// <summary>Velocidade de movimento, em unidades por segundo ao longo dos trechos de rua.</summary>
    [Header("Monstro specs")]
    public float speed;
    /// <summary>Velocidade de rotação, em graus por segundo.</summary>
    public float rotationSpeed;
    /// <summary>Dano causado a um prédio a cada colisão.</summary>
    public float damage;

    /// <summary>
    /// Quando true, o monstro não anda nem gira: a entrada continua sendo lida, mas o FixedUpdate não a aplica.
    /// Ligado e desligado pelas armadilhas (ArmadilhaQTE). Os tanques continuam podendo capturar o monstro preso.
    /// </summary>
    [HideInInspector]
    public bool imobilizado = false;

    /// <summary>
    /// Distância máxima, em unidades do mundo, entre o monstro e o cruzamento à frente para que uma direção
    /// perpendicular apertada no meio de um trecho seja aceita como curva antecipada (o monstro segue até o
    /// cruzamento e vira). Mais longe que isso, a perpendicular é ignorada e o monstro fica parado.
    /// A grade tem 1 unidade por célula. Com speed 12, cada unidade equivale a cerca de 83 ms de caminhada.
    /// Com 0, a curva só é aceita com o monstro exatamente no cruzamento.
    /// </summary>
    [Header("Curva antecipada")]
    public float janelaAntecipacao = 2f;

    // Código desativado: prefab de partículas para a colisão, reservado para um efeito futuro (por exemplo, fumaça quando o monstro morrer).
    /*[Header("Partículas ao colidir")]
    public GameObject particulasColisao;*/

    //Variáveis usadas na movimentação: valores de -1, 0 ou 1 lidos da entrada
    float horizontal;
    float vertical;

    /// <summary>Abaixo deste valor, o eixo da entrada é tratado como solto (zona morta do joystick).</summary>
    const float zonaMorta = 0.3f;

    // Estado do movimento na malha.
    // Parado em um cruzamento: noAtual é esse cruzamento e noDestino é -1.
    // Andando em um trecho: noAtual é o cruzamento de onde saiu e noDestino é o cruzamento para onde vai.
    int noAtual = -1;
    int noDestino = -1;
    /// <summary>Direção do trecho que o monstro está percorrendo (Nenhuma quando parado em um cruzamento).</summary>
    Direcao direcaoAtual = Direcao.Nenhuma;
    /// <summary>Direção pedida pela entrada no último Update. Lida no FixedUpdate, onde o movimento acontece.</summary>
    Direcao direcaoPedida = Direcao.Nenhuma;

    /// <summary>
    /// Prepara o Rigidbody para o movimento em grade e coloca o monstro no cruzamento livre mais próximo,
    /// mantendo a altura (Y) que ele tem na cena.
    /// </summary>
    void Start()
    {
        rb = GetComponent<Rigidbody>();

        // Cinemático: o Rigidbody só se move por MovePosition, sem gravidade nem empurrões de colisão.
        // Continua disparando OnTriggerEnter ao entrar nos gatilhos dos prédios.
        rb.isKinematic = true;
        rb.useGravity = false;
        // Interpolate suaviza a posição desenhada entre dois FixedUpdate. Sem isso, a CameraFollow, que lê a
        // posição no LateUpdate de cada frame, mostraria o monstro tremendo.
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        noAtual = GridMap.instance.NoMaisProximo(transform.position);
        if (noAtual != -1)
        {
            Vector3 inicio = GridMap.instance.PosicaoDoNo(noAtual, transform.position.y);
            transform.position = inicio;
            rb.position = inicio;
        }
    }

    /// <summary>
    /// A cada frame: lê a entrada e a converte em uma das quatro direções.
    /// O movimento e a rotação são aplicados no FixedUpdate.
    /// </summary>
    void Update()
    {

        //Movimentação
        horizontal = SimpleInput.GetAxisRaw("Horizontal"); //O "Raw" depois de GetAxis faz com que o personagem só mexa enquanto a tecla está pressionada
        vertical = SimpleInput.GetAxisRaw("Vertical");
        // Código desativado: leitura separada para toque (JoystickController) e teclado (Input), substituída pelo SimpleInput acima.
        /*if (Input.touchCount > 0) //maneira antiga que usava diferente pra touch e teclado
        {
            horizontal = JoystickController.joystickInput.x;
            vertical = JoystickController.joystickInput.y;
        }
        else
        {
            horizontal = Input.GetAxisRaw("Horizontal"); //O "Raw" depois de GetAxis faz com que o personagem só mexa enquanto a tecla está pressionada
            vertical = Input.GetAxisRaw("Vertical");
        }*/

        direcaoPedida = DirecaoDaEntrada(horizontal, vertical);
    }

    /// <summary>
    /// Converte os eixos da entrada em uma direção cardeal pelo eixo dominante (o de maior valor absoluto).
    /// Se os dois eixos estiverem abaixo da zona morta, retorna Nenhuma. Em empate exato (por exemplo,
    /// duas setas apertadas na diagonal), vence o eixo horizontal.
    /// </summary>
    Direcao DirecaoDaEntrada(float h, float v)
    {
        float absH = Mathf.Abs(h);
        float absV = Mathf.Abs(v);

        if (absH < zonaMorta && absV < zonaMorta)
        {
            return Direcao.Nenhuma;
        }

        if (absH >= absV)
        {
            return h > 0 ? Direcao.Leste : Direcao.Oeste;
        }
        return v > 0 ? Direcao.Norte : Direcao.Sul;
    }

    /// <summary>
    /// A cada passo de física: anda pela malha na direção pedida, no máximo speed * Time.fixedDeltaTime unidades,
    /// e gira o monstro para a direção em que está andando.
    /// Regras:
    /// - Sem entrada, o monstro para na hora, mesmo no meio de um trecho.
    /// - Imobilizado por uma armadilha, o monstro fica parado onde está e continua do mesmo ponto ao ser solto.
    /// - Em um cruzamento, anda na direção pedida se houver trecho livre nela; senão, fica parado.
    /// - No meio de um trecho, a mesma direção continua e a direção oposta inverte na hora.
    ///   Uma direção perpendicular só move o monstro se o cruzamento à frente (o destino do trecho) tiver
    ///   trecho livre nessa direção e estiver a no máximo janelaAntecipacao unidades: ele segue até lá e vira.
    ///   Caso contrário, a entrada é ignorada e o monstro fica parado, para que, num trecho só horizontal,
    ///   cima e baixo não o façam andar para os lados (e vice-versa num trecho só vertical), e para que a
    ///   curva não seja guardada desde muito antes do cruzamento.
    /// Quando o passo passa de um cruzamento, a distância que sobra é usada já no trecho seguinte,
    /// para a velocidade não cair nas curvas.
    /// </summary>
    void FixedUpdate()
    {
        if (noAtual == -1 || direcaoPedida == Direcao.Nenhuma || imobilizado)
        {
            return;
        }

        GridMap mapa = GridMap.instance;
        Vector3 posicao = rb.position;
        float restante = speed * Time.fixedDeltaTime;
        Direcao direcaoAndada = Direcao.Nenhuma;

        // O limite de voltas protege contra laço infinito caso dois cruzamentos fiquem na mesma posição.
        for (int volta = 0; volta < 8 && restante > 0f; volta++)
        {
            if (noDestino == -1)
            {
                // Parado em um cruzamento: só sai se houver trecho livre na direção pedida.
                int proximo = mapa.Vizinho(noAtual, direcaoPedida);
                if (proximo == -1)
                {
                    break;
                }
                noDestino = proximo;
                direcaoAtual = direcaoPedida;
            }
            else if (direcaoPedida == GridMap.Oposta(direcaoAtual))
            {
                // Meio do trecho, direção oposta: inverte na hora trocando origem e destino.
                int origem = noAtual;
                noAtual = noDestino;
                noDestino = origem;
                direcaoAtual = direcaoPedida;
            }

            Vector3 alvo = mapa.PosicaoDoNo(noDestino, posicao.y);
            float distancia = Vector3.Distance(posicao, alvo);

            if (direcaoPedida != direcaoAtual
                && (mapa.Vizinho(noDestino, direcaoPedida) == -1 || distancia > janelaAntecipacao))
            {
                // Meio do trecho, direção perpendicular sem rua livre no cruzamento à frente, ou com o cruzamento
                // ainda fora da janela de antecipação: ignora a entrada.
                break;
            }
            // Meio do trecho com a mesma direção, ou perpendicular com rua livre no cruzamento à frente e dentro
            // da janela: segue na direção atual até esse cruzamento, onde a próxima volta do laço faz a curva.
            direcaoAndada = direcaoAtual;

            if (restante < distancia)
            {
                posicao += GridMap.ParaVetor(direcaoAtual) * restante;
                restante = 0f;
            }
            else
            {
                // Chegou ao cruzamento: a próxima volta do laço decide se continua, vira ou para.
                posicao = alvo;
                restante -= distancia;
                noAtual = noDestino;
                noDestino = -1;
                direcaoAtual = Direcao.Nenhuma;
            }
        }

        rb.MovePosition(posicao);

        //Rotação: gira em direção ao movimento, limitado a rotationSpeed graus por segundo
        if (direcaoAndada != Direcao.Nenhuma)
        {
            Quaternion toRotation = Quaternion.LookRotation(GridMap.ParaVetor(direcaoAndada), Vector3.up);
            rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, toRotation, rotationSpeed * Time.fixedDeltaTime));
        }
    }

    /// <summary>
    /// Causa dano ao entrar no trigger de um prédio vivo e soma 1 ponto.
    /// Triggers sem PrediosScript são ignorados, o que evita NullReferenceException ao tocar outros triggers da cena.
    /// Prédios já destruídos também são ignorados: o método retorna sem causar dano nem somar ponto.
    /// Atenção: com o movimento em grade, o monstro passa sempre pela linha central da rua. O dano só acontece
    /// se a cápsula do monstro, nessa linha, alcançar os gatilhos em cruz do prédio. Se as casas não estiverem
    /// recebendo dano, o alcance (tamanho dos gatilhos ou do colisor do monstro) precisa ser ajustado.
    /// </summary>
    void OnTriggerEnter(Collider other)
    {
        PrediosScript predio = other.gameObject.GetComponent<PrediosScript>();
        if (predio == null || !predio.alive) //O teste de alive é necessário porque o +1 abaixo é somado aqui, e não em TakeDamage: sem ele, uma batida em prédio destruído ainda daria ponto
        {
            return;
        }

        predio.TakeDamage(damage);
        //Instantiate(particulasColisao, transform.position, Quaternion.identity); //Inicia as partículas na colisão
        Pontuacao.score += 1;
    }

}
