using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Vida, dano e destruição de um prédio.
/// MonstroScript chama <see cref="TakeDamage"/> a cada batida. Cada batida gera partículas, som e o texto "+1".
/// Quando a vida chega a zero, o prédio soma <see cref="bonusScore"/> em Pontuacao, toca o som de demolição
/// e é trocado pelo modelo destruído. Os prédios ficam como filhos de um quarteirão, cujo QuarteiraoPontos
/// dá o bônus quando todos forem destruídos.
/// </summary>
public class PrediosScript : MonoBehaviour
{
    /// <summary>Vida máxima do prédio. Definida no Inspector.</summary>
    public float health;
    /// <summary>Vida atual. Começa igual a health e diminui a cada batida.</summary>
    public float currentHealth;
    /// <summary>Indica se o prédio ainda está de pé.</summary>
    public bool alive = true;
    /// <summary>Pontos extras dados quando o prédio é destruído (normalmente maior em prédios maiores).</summary>
    public int bonusScore;

    private int pontosGanhos = 0; //Pontos da batida atual, exibidos no texto flutuante

    /// <summary>Objeto do prédio inteiro, destruído quando o prédio cai.</summary>
    public GameObject inicialState;
    /// <summary>Prefab do prédio destruído, criado no lugar de inicialState.</summary>
    public GameObject destroyed;

    /// <summary>Partículas criadas a cada batida.</summary>
    [Header("Partículas emitidias")]
    public GameObject particulasColisao;
    /// <summary>Partículas criadas quando o prédio é destruído.</summary>
    public GameObject particulasDestruicao;
    /// <summary>Prefab do texto flutuante "+N" que mostra os pontos ganhos.</summary>
    public GameObject txtPontuacaoPrefab;
    /// <summary>Som de cada batida.</summary>
    public AudioClip damageSoundFX;
    /// <summary>Som da destruição.</summary>
    public AudioClip demolitionSoundFX;
    public float alturaTextoPontos; //altura (eixo Y) em que o texto de pontos aparece na cena

    /// <summary>Começa vivo e com a vida cheia.</summary>
    void Start()
    {
        alive = true;
        currentHealth = health;
    }

    /// <summary>
    /// Aplica dano ao prédio: desconta a vida, cria partículas, toca o som de batida e mostra o texto de pontos.
    /// Se a vida chegar a zero, destrói o prédio. Um prédio já destruído ignora a chamada, sem nenhum efeito.
    /// Os efeitos (partículas, som e texto) são opcionais: cada um só é criado se a referência existir, para que
    /// um campo vazio no Inspector não lance exceção e interrompa a pontuação (o bônus aqui e o +1 em MonstroScript).
    /// </summary>
    /// <param name="damageIntensity">Quanto de vida retirar.</param>
    public void TakeDamage(float damageIntensity)
    {
        if (!alive) //Se o prédio já foi destruído, para aqui antes de qualquer efeito. O "!" significa "não": "se não está vivo".
        {
            return;
        }

        currentHealth -= damageIntensity;
        if (particulasColisao != null) //Instantiate com prefab vazio lança exceção, que interromperia TakeDamage e o +1 de MonstroScript
        {
            Instantiate(particulasColisao, transform.position, Quaternion.identity);
        }
        if (SoundFXManager.instance != null) //Sem SoundFXManager na cena, pula o som: a exceção interromperia TakeDamage e o +1 de MonstroScript
        {
            SoundFXManager.instance.PlaySoundFXClip(damageSoundFX, transform, 1f);
        }
        pontosGanhos = 1; //Corresponde ao ponto que MonstroScript soma em cada batida

        if (currentHealth <= 0)
        {
            // Vida chegou a zero: trava em 0, marca como destruído, esconde o objeto e soma o bônus de destruição.
            // O texto passa a mostrar só o bônus (o +1 da batida continua somado por MonstroScript).
            currentHealth = 0;
            alive = false;
            gameObject.SetActive(false);
            Pontuacao.score = Pontuacao.score + bonusScore;
            pontosGanhos = bonusScore;
            if (particulasDestruicao != null)
            {
                Instantiate(particulasDestruicao, transform.position, Quaternion.identity);
            }
            if (SoundFXManager.instance != null) //Sem SoundFXManager na cena, pula o som e segue para a troca de modelo
            {
                SoundFXManager.instance.PlaySoundFXClip(demolitionSoundFX, transform, 1f); //Toca o som de destruição
            }
            Replace(inicialState, destroyed);
        }

        ShowPontosGanhos(pontosGanhos);
    }

    /// <summary>
    /// Troca o estado do prédio de inteiro para destruído: cria state2 com a mesma posição e rotação
    /// de state1 e destrói state1. O objeto criado não fica como filho do quarteirão.
    /// Sem state2, state1 é destruído mesmo assim: é a destruição de state1 que esvazia o quarteirão e libera o
    /// bônus de QuarteiraoPontos. Sem state1, não há posição para o modelo destruído, e nada é criado.
    /// </summary>
    void Replace(GameObject state1, GameObject state2) {
        if (state1 == null)
        {
            return;
        }

        if (state2 != null)
        {
            Instantiate(state2, state1.transform.position, state1.transform.rotation); //pega a posição e rotação do prédio anterior e replica no novo
        }
        Destroy(state1);
    }

    /// <summary>
    /// Cria o texto flutuante "+N" acima do prédio, deitado (rotação de 90° em X) para ser lido pela câmera vista de cima.
    /// Sem prefab, ou se o prefab não tiver um componente de texto TextMeshPro, não mostra nada.
    /// </summary>
    void ShowPontosGanhos(int pontuacao)
    {
        if (txtPontuacaoPrefab == null)
        {
            return;
        }

        Vector3 posicao = transform.position;
        posicao.y = alturaTextoPontos; //define o y em um ponto mais alto que a construção para que o texto seja visível
        var go = Instantiate(txtPontuacaoPrefab, posicao, Quaternion.Euler(90, 0, 0));
        TMP_Text texto = go.GetComponent<TMP_Text>();
        if (texto != null)
        {
            texto.text = "+" + pontuacao.ToString();
        }
    }
}