using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Painel da interface que mostra ao jogador quais setas apertar para quebrar a armadilha que prende o monstro.
/// As setas aparecem como ícones, e não só por cor: cada ícone usa o mesmo sprite de seta apontando para a
/// direita, girado para a direção certa. A seta da vez fica maior (escalaDestaque) e a outra fica no tamanho normal,
/// então a ordem da alternância também não depende de cor.
/// Usa o padrão Singleton, como o MonstroManager: deve existir apenas um PainelQTE por cena. As armadilhas
/// (ArmadilhaQTE) o encontram por <see cref="instance"/>, sem referência no Inspector.
/// Este componente deve ficar em um objeto que comece ativo, porque é o Awake dele que esconde o conteúdo.
/// </summary>
public class PainelQTE : MonoBehaviour
{

    #region Singleton

    /// <summary>Instância ativa do PainelQTE na cena.</summary>
    public static PainelQTE instance;

    /// <summary>Registra esta instância e esconde o conteúdo até alguma armadilha prender o monstro.</summary>
    void Awake()
    {
        instance = this;
        Esconder();
    }

    #endregion

    /// <summary>Objeto que agrupa os elementos visíveis do painel. É ele que aparece e some.</summary>
    [Header("Elementos da tela")]
    public GameObject conteudo;
    /// <summary>Ícone da primeira seta da combinação. A imagem deve ser uma seta apontando para a direita.</summary>
    public RectTransform iconePrimeiraSeta;
    /// <summary>Ícone da segunda seta da combinação. A imagem deve ser uma seta apontando para a direita.</summary>
    public RectTransform iconeSegundaSeta;

    /// <summary>Escala do ícone da seta que deve ser apertada agora. A outra seta fica com escala 1.</summary>
    [Header("Destaque")]
    public float escalaDestaque = 1.4f;

    /// <summary>
    /// Mostra o painel com as duas setas da combinação.
    /// proxima é 0 quando a vez é da primeira seta e 1 quando é da segunda.
    /// </summary>
    public void Mostrar(SetaQTE primeira, SetaQTE segunda, int proxima)
    {
        if (conteudo != null)
        {
            conteudo.SetActive(true);
        }
        Ajustar(iconePrimeiraSeta, primeira, proxima == 0);
        Ajustar(iconeSegundaSeta, segunda, proxima == 1);
    }

    /// <summary>Esconde o painel.</summary>
    public void Esconder()
    {
        if (conteudo != null)
        {
            conteudo.SetActive(false);
        }
    }

    /// <summary>Gira o ícone para a direção da seta e aplica a escala de destaque se for a seta da vez.</summary>
    void Ajustar(RectTransform icone, SetaQTE seta, bool daVez)
    {
        if (icone == null)
        {
            return;
        }
        icone.localEulerAngles = new Vector3(0f, 0f, AnguloDa(seta));
        float escala = daVez ? escalaDestaque : 1f;
        icone.localScale = new Vector3(escala, escala, 1f);
    }

    /// <summary>
    /// Ângulo no eixo Z, em graus, que leva um sprite de seta apontando para a direita até a direção pedida.
    /// Na interface, ângulos positivos giram no sentido anti-horário.
    /// </summary>
    static float AnguloDa(SetaQTE seta)
    {
        switch (seta)
        {
            case SetaQTE.Cima: return 90f;
            case SetaQTE.Esquerda: return 180f;
            case SetaQTE.Baixo: return -90f;
            default: return 0f;
        }
    }

}
