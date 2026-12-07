using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.Serialization;

/// <summary>
/// Vida, dano e destruição de um prédio.
/// MonstroScript chama <see cref="TakeDamage"/> a cada batida. Cada batida gera partículas, som e o texto "+1".
/// Quando a vida chega a zero, o prédio soma <see cref="bonusScore"/> em Pontuacao, toca o som de demolição
/// e é trocado pelo modelo destruído. Se <see cref="intermediary"/> estiver preenchido, o prédio mostra esse modelo
/// a partir do golpe que deixa a vida na metade ou menos (e ainda acima de zero).
/// Os prédios ficam como filhos de um quarteirão, cujo QuarteiraoPontos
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
    /// <summary>
    /// Prefab opcional do prédio danificado, mostrado quando a vida cai para a metade de health ou menos, ainda acima de zero.
    /// Deve conter só o visual (malhas e materiais): os colisores dele são desativados para que o colisor e os gatilhos
    /// do prédio continuem sendo os únicos, e um PrediosScript dentro dele é removido, porque impediria o bônus do quarteirão.
    /// Vazio, o prédio passa direto do estado inicial para o destruído.
    /// </summary>
    [FormerlySerializedAs("intermediario")] //Recupera o prefab já arrastado no Inspector quando o campo se chamava "intermediario"
    public GameObject intermediary;
    /// <summary>Prefab do prédio destruído, criado no lugar de inicialState.</summary>
    public GameObject destroyed;

    private bool intermediaryShown = false; //Garante que a troca para o modelo intermediário aconteça uma única vez
    private GameObject intermediaryCreated; //Cópia do modelo intermediário na cena, removida quando o prédio é destruído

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
            if (intermediaryCreated != null)
            {
                Destroy(intermediaryCreated); //O modelo intermediário não pode continuar na cena ao lado do modelo destruído
            }
            Replace(inicialState, destroyed);
        }
        else if (currentHealth <= health / 2f)
        {
            // Vida na metade ou menos, mas acima de zero. Um golpe que zera a vida de uma vez cai no bloco acima,
            // e o prédio vai direto para o modelo destruído, sem mostrar o intermediário.
            ShowIntermediary();
        }

        ShowPontosGanhos(pontosGanhos);
    }

    /// <summary>
    /// Mostra o modelo intermediário no lugar do visual do prédio, uma única vez.
    /// O objeto que tem este script não é destruído nem desativado, porque ele guarda a vida, recebe as batidas do
    /// monstro pelos gatilhos e é contado por QuarteiraoPontos: destruí-lo aqui liberaria o bônus do quarteirão cedo demais.
    /// Por isso a troca só desliga os Renderers de inicialState (ou deste objeto, se inicialState estiver vazio),
    /// mantendo colisores e gatilhos ativos, e cria o intermediário como filho deste objeto, na posição e rotação do
    /// modelo original. O filho é criado mantendo a escala do prefab no mundo, como acontece com o modelo destruído.
    /// Sem prefab em <see cref="intermediary"/>, não faz nada.
    /// </summary>
    void ShowIntermediary()
    {
        if (intermediaryShown || intermediary == null)
        {
            return;
        }
        intermediaryShown = true;

        GameObject modeloOriginal = inicialState != null ? inicialState : gameObject;

        // Os Renderers são desligados antes de criar o intermediário: depois, ele também seria encontrado aqui,
        // por ser filho deste objeto, e ficaria invisível.
        foreach (Renderer r in modeloOriginal.GetComponentsInChildren<Renderer>())
        {
            r.enabled = false;
        }

        intermediaryCreated = Instantiate(intermediary, modeloOriginal.transform.position, modeloOriginal.transform.rotation);
        intermediaryCreated.transform.SetParent(transform, true); //true mantém posição, rotação e escala no mundo

        // Colisores do intermediário ficariam somados ao colisor sólido e aos gatilhos do prédio e mudariam o alcance das batidas.
        foreach (Collider c in intermediaryCreated.GetComponentsInChildren<Collider>(true))
        {
            c.enabled = false;
        }
        // Um PrediosScript no intermediário seria contado por QuarteiraoPontos como mais um prédio, que nunca é destruído.
        foreach (PrediosScript p in intermediaryCreated.GetComponentsInChildren<PrediosScript>(true))
        {
            Debug.LogWarning("O prefab intermediário de " + name + " tem PrediosScript; o componente foi removido da cópia criada.");
            Destroy(p);
        }
    }

    /// <summary>
    /// Troca o estado do prédio para destruído: cria state2 com a mesma posição e rotação
    /// de state1 e destrói state1. O objeto criado não fica como filho do quarteirão.
    /// Sem state2, state1 é destruído mesmo assim: é a destruição de state1 que esvazia o quarteirão e libera o
    /// bônus de QuarteiraoPontos. Sem state1, não há posição para o modelo destruído, e nada é criado.
    /// </summary>
    void Replace(GameObject state1, GameObject state2)
    {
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