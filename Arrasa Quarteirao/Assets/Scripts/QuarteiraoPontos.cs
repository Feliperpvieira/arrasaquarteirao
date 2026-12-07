using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Bônus por quarteirão destruído.
/// Fica no objeto pai de um quarteirão, cujos filhos são os prédios (PrediosScript). Quando o pai fica
/// sem nenhum filho, soma <see cref="bonusQuarteiraoScore"/> em Pontuacao, toca um som, mostra o texto
/// do bônus e se desativa para não pontuar de novo.
/// </summary>
public class QuarteiraoPontos : MonoBehaviour
{
    /// <summary>Pontos dados quando todos os prédios do quarteirão forem destruídos.</summary>
    public int bonusQuarteiraoScore;
    /// <summary>Prefab do texto flutuante "+N" do bônus.</summary>
    public GameObject txtBonusPrefab;
    /// <summary>Som tocado quando o quarteirão inteiro é destruído.</summary>
    public AudioClip destroyedBlockFX;

    /// <summary>
    /// Verifica a cada frame se o quarteirão ficou sem filhos. Filhos apenas desativados continuam contando:
    /// o bônus só sai quando cada prédio é removido com Destroy (o que PrediosScript.Replace faz com inicialState).
    /// </summary>
    void Update()
    {
        if (transform.childCount == 0)
        {
            Pontuacao.score = Pontuacao.score + bonusQuarteiraoScore;
            if (SoundFXManager.instance != null) //Sem SoundFXManager na cena, pula o som; a exceção impediria o enabled = false abaixo e o bônus seria somado de novo a cada frame
            {
                SoundFXManager.instance.PlaySoundFXClip(destroyedBlockFX, transform, 1f);
            }
            ShowPontosBonus();
            enabled = false;
        }
    }

    /// <summary>
    /// Cria o texto "+N" do bônus acima do centro do quarteirão, deitado para a câmera vista de cima.
    /// Sem prefab, ou se o prefab não tiver um componente de texto TextMeshPro, não mostra nada: uma exceção aqui
    /// impediria o enabled = false de Update, e o bônus seria somado de novo a cada frame.
    /// </summary>
    void ShowPontosBonus()
    {
        if (txtBonusPrefab == null)
        {
            return;
        }

        Vector3 posicao = transform.position;
        posicao.y = 6f; //define o y em um ponto mais alto que a construção para que o texto seja visível

        var go = Instantiate(txtBonusPrefab, posicao, Quaternion.Euler(90, 0, 0));
        TMP_Text texto = go.GetComponent<TMP_Text>();
        if (texto != null)
        {
            texto.text = "+" + bonusQuarteiraoScore.ToString();
        }
    }

}
