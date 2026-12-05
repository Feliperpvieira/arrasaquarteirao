using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Movimento e ataque do monstro (jogador).
/// Lê a entrada do teclado ou do joystick virtual pelo SimpleInput, move o monstro pelo Rigidbody,
/// gira o modelo na direção do movimento e, ao encostar em um prédio, causa dano (PrediosScript.TakeDamage)
/// e soma 1 ponto em Pontuacao.
/// </summary>
public class MonstroScript : MonoBehaviour
{

    /// <summary>Rigidbody do monstro. Preenchido automaticamente em Start.</summary>
    public Rigidbody rb;

    /// <summary>Velocidade de movimento, em unidades por segundo.</summary>
    [Header("Monstro specs")]
    public float speed;
    /// <summary>Velocidade de rotação, em graus por segundo.</summary>
    public float rotationSpeed;
    /// <summary>Dano causado a um prédio a cada colisão.</summary>
    public float damage;

    // Código desativado: prefab de partículas para a colisão, reservado para um efeito futuro (por exemplo, fumaça quando o monstro morrer).
    /*[Header("Partículas ao colidir")]
    public GameObject particulasColisao;*/

    //Variáveis usadas na movimentação: valores de -1, 0 ou 1 lidos da entrada
    float horizontal;
    float vertical;

    /// <summary>Obtém o Rigidbody do próprio objeto.</summary>
    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    /// <summary>
    /// A cada frame: lê a entrada, define a velocidade do Rigidbody e gira o monstro suavemente
    /// para a direção em que está andando.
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


        // Direção no plano XZ. Normalize faz a diagonal ter a mesma velocidade que as direções retas.
        Vector3 movementDirection = new Vector3(horizontal, 0, vertical);
        movementDirection.Normalize();

        //Movimento: sem entrada, a direção é zero e o monstro para na hora
        rb.velocity = movementDirection * speed;

        //Rotação: gira em direção ao movimento, limitado a rotationSpeed graus por segundo
        if (movementDirection != Vector3.zero)
        {
            Quaternion toRotation = Quaternion.LookRotation(movementDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, toRotation, rotationSpeed * Time.deltaTime);
        }
    }

    /// <summary>
    /// Causa dano ao entrar no trigger de um prédio vivo e soma 1 ponto.
    /// Triggers sem PrediosScript são ignorados, o que evita NullReferenceException ao tocar outros triggers da cena.
    /// Prédios já destruídos também são ignorados: o método retorna sem causar dano nem somar ponto.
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
