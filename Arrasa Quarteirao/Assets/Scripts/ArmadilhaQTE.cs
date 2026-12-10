using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>As quatro setas do teclado que podem fazer parte da combinação de uma armadilha.</summary>
public enum SetaQTE
{
    Cima,
    Baixo,
    Esquerda,
    Direita
}

/// <summary>
/// Armadilha fixa no mapa que imobiliza o monstro quando ele entra no gatilho dela.
/// Ciclo da armadilha:
/// - Armada: mostra o modelo de <see cref="prefabDesativado"/> e espera o monstro.
/// - Disparada: o monstro entra no gatilho e fica imobilizado (MonstroScript.imobilizado). Mostra o modelo de
///   <see cref="prefabAtivado"/>. A armadilha não captura: só os tanques terminam a partida.
/// - Soltura automática: depois de <see cref="tempoSoltura"/> segundos presa, o monstro é solto e a armadilha volta
///   a ficar armada no mesmo lugar. Ela só dispara de novo quando o monstro sair do gatilho e entrar outra vez.
/// - Quebra por QTE: enquanto preso, o jogador aperta as duas setas sorteadas para esta armadilha, alternando
///   (primeira, segunda, primeira, ...). Cada seta certa na vez certa conta um golpe. Ao chegar a
///   <see cref="golpesNecessarios"/>, o monstro é solto e a armadilha é destruída, sumindo do mapa.
/// As setas são sorteadas uma vez no Start, então cada armadilha tem a sua combinação durante a partida.
/// Recarregar a cena devolve todas as armadilhas ao estado inicial, com um novo sorteio.
/// As setas a apertar são mostradas pelo PainelQTE da cena, como ícones de seta.
/// Ao adicionar este script, a Unity cria um BoxCollider no objeto, que deve ser marcado como Is Trigger. O monstro tem Rigidbody cinemático, o que basta para
/// o gatilho disparar.
/// </summary>
[RequireComponent(typeof(BoxCollider))] //Precisa ser um tipo concreto: com typeof(Collider), que é abstrato, a Unity não consegue criar o colisor e recusa adicionar o script
public class ArmadilhaQTE : MonoBehaviour
{
    /// <summary>Prefab do modelo mostrado com a armadilha armada, esperando o monstro. Criado como filho no Start.</summary>
    [Header("Modelos")]
    public GameObject prefabDesativado;
    /// <summary>Prefab do modelo mostrado com a armadilha disparada, prendendo o monstro. Criado como filho no Start.</summary>
    public GameObject prefabAtivado;

    /// <summary>Segundos que o monstro fica preso até a armadilha soltá-lo sozinha, se o QTE não for concluído.</summary>
    [Header("Regras")]
    [Min(0f)]
    public float tempoSoltura = 3f;
    /// <summary>Quantidade de setas certas, apertadas na ordem alternada, para quebrar a armadilha.</summary>
    [Min(1)]
    public int golpesNecessarios = 10;

    /// <summary>As duas setas sorteadas para esta armadilha, na ordem em que devem ser alternadas.</summary>
    SetaQTE[] combinacao = new SetaQTE[2];

    /// <summary>Instâncias dos dois modelos, filhas desta armadilha.</summary>
    GameObject modeloDesativado;
    GameObject modeloAtivado;

    /// <summary>Monstro preso nesta armadilha. Nulo enquanto ela está armada.</summary>
    MonstroScript monstroPreso;
    /// <summary>Golpes certos dados desde que o monstro foi preso. Par: a próxima seta é a primeira; ímpar: a segunda.</summary>
    int golpesDados;
    /// <summary>Segundos que faltam para a soltura automática.</summary>
    float tempoRestante;

    /// <summary>Cria os dois modelos como filhos, sorteia a combinação de setas e deixa a armadilha armada.</summary>
    void Start()
    {
        modeloDesativado = CriarModelo(prefabDesativado);
        modeloAtivado = CriarModelo(prefabAtivado);
        SortearCombinacao();
        MostrarModelo(false);
    }

    /// <summary>
    /// Instancia o prefab como filho, na mesma posição e rotação da armadilha.
    /// Retorna nulo se o slot estiver vazio, e a armadilha funciona sem aquele modelo.
    /// </summary>
    GameObject CriarModelo(GameObject prefab)
    {
        if (prefab == null)
        {
            return null;
        }
        return Instantiate(prefab, transform.position, transform.rotation, transform);
    }

    /// <summary>
    /// Sorteia duas setas diferentes entre as quatro. A ordem também é sorteada, então há 12 combinações possíveis
    /// (por exemplo, direita e esquerda, esquerda e cima, cima e baixo).
    /// </summary>
    void SortearCombinacao()
    {
        int primeira = Random.Range(0, 4);
        // Sorteia entre as 3 setas que sobram e pula a primeira, para as duas nunca serem iguais.
        int segunda = Random.Range(0, 3);
        if (segunda >= primeira)
        {
            segunda++;
        }
        combinacao[0] = (SetaQTE)primeira;
        combinacao[1] = (SetaQTE)segunda;
    }

    /// <summary>Mostra o modelo disparado (true) ou o armado (false) e esconde o outro.</summary>
    void MostrarModelo(bool disparada)
    {
        if (modeloDesativado != null)
        {
            modeloDesativado.SetActive(!disparada);
        }
        if (modeloAtivado != null)
        {
            modeloAtivado.SetActive(disparada);
        }
    }

    /// <summary>
    /// Prende o monstro quando ele entra no gatilho com a armadilha armada.
    /// Ignora qualquer outro objeto (tanques, por exemplo) e um monstro que já esteja preso em outra armadilha.
    /// </summary>
    void OnTriggerEnter(Collider other)
    {
        if (monstroPreso != null)
        {
            return;
        }

        MonstroScript monstro = other.GetComponentInParent<MonstroScript>();
        if (monstro == null || monstro.imobilizado)
        {
            return;
        }

        monstroPreso = monstro;
        monstroPreso.imobilizado = true;
        golpesDados = 0;
        tempoRestante = tempoSoltura;
        MostrarModelo(true);
        AtualizarPainel();
    }

    /// <summary>
    /// Com o monstro preso: conta o tempo até a soltura automática e lê a seta esperada no QTE.
    /// Nada acontece com o jogo congelado (Time.timeScale = 0), ou seja, no menu de pausa e nas telas de
    /// vitória e derrota: o tempo não corre e as teclas apertadas ali não contam como golpe.
    /// Setas erradas são ignoradas, sem penalidade.
    /// </summary>
    void Update()
    {
        if (monstroPreso == null || Time.timeScale == 0f)
        {
            return;
        }

        if (Input.GetKeyDown(TeclaDa(combinacao[golpesDados % 2])))
        {
            golpesDados++;
            if (golpesDados >= golpesNecessarios)
            {
                Quebrar();
                return;
            }
            AtualizarPainel();
        }

        tempoRestante -= Time.deltaTime;
        if (tempoRestante <= 0f)
        {
            Soltar();
        }
    }

    /// <summary>Tecla do teclado correspondente a cada seta.</summary>
    static KeyCode TeclaDa(SetaQTE seta)
    {
        switch (seta)
        {
            case SetaQTE.Cima: return KeyCode.UpArrow;
            case SetaQTE.Baixo: return KeyCode.DownArrow;
            case SetaQTE.Esquerda: return KeyCode.LeftArrow;
            default: return KeyCode.RightArrow;
        }
    }

    /// <summary>Mostra no PainelQTE as duas setas desta armadilha, destacando a que deve ser apertada agora.</summary>
    void AtualizarPainel()
    {
        if (PainelQTE.instance != null)
        {
            PainelQTE.instance.Mostrar(combinacao[0], combinacao[1], golpesDados % 2);
        }
    }

    /// <summary>Solta o monstro, esconde o painel e volta a armadilha ao estado armado, no mesmo lugar.</summary>
    void Soltar()
    {
        if (monstroPreso != null)
        {
            monstroPreso.imobilizado = false;
            monstroPreso = null;
        }
        if (PainelQTE.instance != null)
        {
            PainelQTE.instance.Esconder();
        }
        MostrarModelo(false);
    }

    /// <summary>Solta o monstro e destroi a armadilha inteira, com os modelos filhos, tirando-a do mapa.</summary>
    void Quebrar()
    {
        Soltar();
        Destroy(gameObject);
    }

    /// <summary>
    /// Garante que o monstro não fique imobilizado para sempre se a armadilha for desativada ou destruída
    /// por outro motivo enquanto o prende.
    /// </summary>
    void OnDisable()
    {
        if (monstroPreso != null)
        {
            Soltar();
        }
    }
}
