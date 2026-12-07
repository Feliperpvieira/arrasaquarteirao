using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Bônus por quarteirão destruído.
/// Fica no objeto pai de um quarteirão, cujos filhos são os prédios (PrediosScript) e, opcionalmente, outros
/// objetos como a calçada. Quando não resta nenhum PrediosScript no quarteirão (em qualquer nível da hierarquia),
/// soma o bônus em Pontuacao, toca um som, mostra o texto do bônus e se desativa para não pontuar de novo.
/// Filhos sem PrediosScript não impedem nem atrasam o bônus.
/// O bônus é proporcional ao tamanho do quarteirão: soma da vida máxima (PrediosScript.health) de todos os
/// prédios do quarteirão multiplicada por <see cref="multiplicadorBonus"/>, arredondada para inteiro.
/// </summary>
public class QuarteiraoPontos : MonoBehaviour
{
    /// <summary>
    /// Pontos de bônus por ponto de vida dos prédios do quarteirão. Com 1, o bônus é igual à soma das vidas;
    /// com 0,5, metade dela; com 2, o dobro. O mesmo valor em todos os quarteirões faz os maiores (mais prédios
    /// ou prédios com mais vida) darem mais bônus que os menores.
    /// </summary>
    public float multiplicadorBonus = 1f;
    /// <summary>Prefab do texto flutuante "+N" do bônus.</summary>
    public GameObject txtBonusPrefab;
    /// <summary>Som tocado quando o quarteirão inteiro é destruído.</summary>
    public AudioClip destroyedBlockFX;

    /// <summary>
    /// Distância, em unidades do mundo, entre o topo do quarteirão e o texto do bônus.
    /// Valores pequenos mantêm o texto quase na altura dos telhados, o que o deixa visualmente centralizado
    /// sobre o quarteirão com a câmera em perspectiva. Aumente se o texto ficar escondido pelos modelos
    /// destruídos ou por outros objetos.
    /// </summary>
    public float margemAcimaDoQuarteirao = 0.5f;

    private Vector3 centroDoQuarteirao; //X/Z: centro visual do quarteirão; Y: topo do quarteirão (ponto mais alto dos Renderers)
    private int bonusQuarteirao; //Pontos somados e exibidos quando o quarteirão inteiro é destruído; calculado em Start

    /// <summary>
    /// Guarda o centro visual, o topo do quarteirão e o valor do bônus enquanto todos os prédios ainda existem.
    /// Precisam ser medidos aqui, e não na hora do bônus: quando o bônus sai, os prédios já foram
    /// destruídos e o modelo destruído criado por PrediosScript.Replace não é filho do quarteirão.
    /// </summary>
    void Start()
    {
        centroDoQuarteirao = CalcularCentro();
        bonusQuarteirao = CalcularBonus();
    }

    /// <summary>
    /// Soma a vida máxima (health, o valor do Inspector) de todos os PrediosScript do quarteirão e de seus
    /// descendentes, inclusive os desativados, os mesmos que Update considera para liberar o bônus, e multiplica
    /// por <see cref="multiplicadorBonus"/>.
    /// Usa health, e não currentHealth, para o resultado não depender da ordem em que os Start dos scripts
    /// rodam nem de batidas já recebidas.
    /// O arredondamento usa Mathf.RoundToInt, que leva valores terminados em ,5 para o inteiro par mais
    /// próximo (2,5 vira 2; 3,5 vira 4). Resultados negativos viram 0, para o bônus nunca tirar pontos.
    /// </summary>
    int CalcularBonus()
    {
        PrediosScript[] predios = GetComponentsInChildren<PrediosScript>(true);
        float somaDasVidas = 0f;
        foreach (PrediosScript predio in predios)
        {
            somaDasVidas += predio.health;
        }
        return Mathf.Max(0, Mathf.RoundToInt(somaDasVidas * multiplicadorBonus));
    }

    /// <summary>
    /// Verifica a cada frame se ainda existe algum PrediosScript no quarteirão ou em seus descendentes.
    /// O bônus só sai quando o objeto que contém cada PrediosScript é removido com Destroy (o que
    /// PrediosScript.Replace faz com inicialState). Como Destroy só remove o objeto no fim do frame,
    /// o bônus aparece no frame seguinte ao da destruição do último prédio.
    /// Prédios desativados continuam contando (includeInactive = true); sem isso, desativar um prédio
    /// liberaria o bônus. Um quarteirão que já começa sem nenhum PrediosScript dá o bônus no primeiro frame.
    /// </summary>
    void Update()
    {
        if (GetComponentInChildren<PrediosScript>(true) == null)
        {
            Pontuacao.score = Pontuacao.score + bonusQuarteirao;
            if (SoundFXManager.instance != null) //Sem SoundFXManager na cena, pula o som; a exceção impediria o enabled = false abaixo e o bônus seria somado de novo a cada frame
            {
                SoundFXManager.instance.PlaySoundFXClip(destroyedBlockFX, transform, 1f);
            }
            ShowPontosBonus();
            enabled = false;
        }
    }

    /// <summary>
    /// Calcula o ponto sobre o qual o texto do bônus é centralizado, a partir da caixa que envolve todos os
    /// Renderers ativos do quarteirão e de seus descendentes (prédios, calçada e outros modelos):
    /// X e Z são o centro da caixa, e Y é o topo dela (o ponto mais alto do quarteirão).
    /// A posição do objeto pai não é usada como centro porque o pivô dele pode estar em qualquer ponto,
    /// sem relação com onde os prédios foram colocados.
    /// Sem nenhum Renderer ativo no quarteirão, usa a posição do próprio objeto pai.
    /// </summary>
    Vector3 CalcularCentro()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return transform.position;
        }

        Bounds caixa = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            caixa.Encapsulate(renderers[i].bounds);
        }
        Vector3 ponto = caixa.center;
        ponto.y = caixa.max.y;
        return ponto;
    }

    /// <summary>
    /// Cria o texto "+N" do bônus logo acima do topo do quarteirão, no centro visual dele, deitado para a
    /// câmera vista de cima.
    /// A altura acompanha o topo do quarteirão em vez de ser um valor fixo bem acima dele por causa da
    /// paralaxe da câmera em perspectiva: quanto mais perto da câmera o texto fica em relação aos telhados,
    /// mais ele aparece deslocado na tela para longe do centro da câmera, mesmo estando na posição certa no mundo.
    /// Limitação: o texto fica pouco acima dos telhados deste quarteirão, então objetos mais altos que ele
    /// (prédios vizinhos mais altos, o monstro, tanques ou o modelo destruído) podem encobri-lo quando ficam
    /// entre ele e a câmera. Nesse caso, aumente <see cref="margemAcimaDoQuarteirao"/>.
    /// Sem prefab, ou se o prefab não tiver um componente de texto TextMeshPro, não mostra nada: uma exceção aqui
    /// impediria o enabled = false de Update, e o bônus seria somado de novo a cada frame.
    /// </summary>
    void ShowPontosBonus()
    {
        if (txtBonusPrefab == null)
        {
            return;
        }

        Vector3 posicao = centroDoQuarteirao;
        posicao.y = centroDoQuarteirao.y + margemAcimaDoQuarteirao;

        var go = Instantiate(txtBonusPrefab, posicao, Quaternion.Euler(90, 0, 0));
        TMP_Text texto = go.GetComponent<TMP_Text>();
        if (texto != null)
        {
            texto.text = "+" + bonusQuarteirao.ToString();
        }
    }

}
