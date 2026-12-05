using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controla a animação de abrir e fechar de uma guarita (cancela).
/// Repassa o valor de <see cref="aberto"/> ao parâmetro booleano "aberto" do Animator a cada frame;
/// as transições entre as animações de aberto e fechado ficam definidas no Animator Controller.
/// </summary>
public class GuaritaRotation : MonoBehaviour
{
    /// <summary>Animator da guarita, que deve ter um parâmetro booleano chamado "aberto".</summary>
    public Animator animator;

    /// <summary>
    /// Estado desejado da guarita. Nenhum script deste conjunto altera o valor: ele vem do Inspector,
    /// de uma animação ou de outro componente.
    /// </summary>
    public bool aberto;

    // Código desativado: variáveis da versão por corrotina (ver Coroutine abaixo).
    //public int tempoIntervalo;
    //float angle = 90f;

    /// <summary>Sem efeito: só contém a chamada desativada da corrotina.</summary>
    void Start()
    {
        //StartCoroutine(Coroutine());
    }

    /// <summary>Envia o estado de <see cref="aberto"/> ao Animator a cada frame.</summary>
    void Update()
    {
        if (aberto)
        {
            animator.SetBool("aberto", true);
        }
        else
        {
            animator.SetBool("aberto", false);
        }
    }

    // Código desativado: versão que girava a guarita por código, alternando 90° e -90° a cada tempoIntervalo segundos.
    /*IEnumerator Coroutine()
    {
        while (true)
        {
            if (angle == 90f)
            {
                angle = -90f;
            }
            else if(angle == -90f)
            {
                angle = 90f;
            }
            transform.rotation = new Quaternion(angle, 0, 0, 0);
            yield return new WaitForSeconds(tempoIntervalo);
        }
    }*/

}
