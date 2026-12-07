using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// As quatro direções em que monstro e tanques podem andar no plano XZ.
/// Norte é +Z, Sul é -Z, Leste é +X e Oeste é -X. Nenhuma indica ausência de direção.
/// </summary>
public enum Direcao
{
    Nenhuma,
    Norte,
    Sul,
    Leste,
    Oeste
}

/// <summary>
/// Malha de ruas usada pelo movimento em grade, no estilo PacMan.
/// O mapa é descrito só pela linha central de cada rua: <see cref="ruasX"/> guarda o X das ruas verticais
/// (que correm ao longo do eixo Z) e <see cref="ruasZ"/> guarda o Z das ruas horizontais (que correm ao longo do eixo X).
/// Cada cruzamento de um X com um Z é um nó. Dois nós vizinhos na mesma linha formam um trecho.
/// Ao montar a malha, cada nó e cada trecho passa por um teste de física (Physics.CheckBox) contra os colisores
/// sólidos da layer <see cref="camadaPredios"/>: se encontrar algum, o nó ou o trecho fica bloqueado.
/// A malha é montada uma vez por partida e não muda quando um prédio é destruído.
/// Usa o padrão Singleton, como o MonstroManager: deve existir apenas um GridMap por cena.
/// </summary>
public class GridMap : MonoBehaviour
{

    #region Singleton

    /// <summary>Instância ativa do GridMap na cena.</summary>
    public static GridMap instance;

    /// <summary>
    /// Registra esta instância. Awake roda antes de qualquer Start, então MonstroScript e InimigoController
    /// já encontram o valor pronto no Start deles.
    /// </summary>
    void Awake()
    {
        instance = this;
    }

    #endregion

    /// <summary>X do centro de cada rua vertical (que corre ao longo do eixo Z). A ordem não importa.</summary>
    [Header("Linha central das ruas")]
    public float[] ruasX;
    /// <summary>Z do centro de cada rua horizontal (que corre ao longo do eixo X). A ordem não importa.</summary>
    public float[] ruasZ;

    /// <summary>Layers dos colisores sólidos dos prédios. Só colisores dessas layers bloqueiam nós e trechos.</summary>
    [Header("Teste de bloqueio")]
    public LayerMask camadaPredios;
    /// <summary>
    /// Meia-largura da caixa de teste, em unidades, medida para os lados da linha central da rua.
    /// Com 0,5, a caixa tem 1 unidade de largura: um prédio só bloqueia se invadir essa faixa central.
    /// </summary>
    public float espessuraTeste = 0.5f;
    /// <summary>Altura (Y, no mundo) do centro da caixa de teste.</summary>
    public float alturaCentroTeste = 1.5f;
    /// <summary>Meia-altura da caixa de teste. Com centro 1,5 e meia-altura 5, a caixa vai de Y = -3,5 até Y = 6,5.</summary>
    public float meiaAlturaTeste = 5f;

    // Cópias ordenadas e sem repetição de ruasX e ruasZ. O nó da coluna ix e da linha iz tem índice iz * xs.Length + ix.
    float[] xs;
    float[] zs;

    // noLivre[i] indica se o nó i não encosta em prédio.
    // trechoLeste[i] indica se existe trecho livre do nó i até o vizinho em +X; trechoNorte[i], até o vizinho em +Z.
    // Os trechos para Oeste e Sul são lidos no nó vizinho (o trecho Oeste de i é o trecho Leste do nó à esquerda).
    bool[] noLivre;
    bool[] trechoLeste;
    bool[] trechoNorte;

    // Memória reaproveitada pelo BFS, para não criar listas novas a cada chamada.
    int[] bfsAnterior;
    Queue<int> bfsFila = new Queue<int>();

    /// <summary>
    /// Garante que a malha esteja montada mesmo se ninguém pediu nada até aqui.
    /// MonstroScript e InimigoController costumam montá-la antes, na primeira consulta feita no Start deles.
    /// </summary>
    void Start()
    {
        GarantirMontado();
    }

    /// <summary>
    /// Monta a malha na primeira chamada; nas seguintes, não faz nada.
    /// A montagem fica fora do Awake porque, durante os Awake da cena, nem todo colisor tem garantia de já estar
    /// registrado na física. Quando o primeiro Start roda, todos os objetos da cena já passaram pelo Awake.
    /// </summary>
    void GarantirMontado()
    {
        if (noLivre != null)
        {
            return;
        }

        xs = OrdenarSemRepeticao(ruasX);
        zs = OrdenarSemRepeticao(ruasZ);

        int total = xs.Length * zs.Length;
        noLivre = new bool[total];
        trechoLeste = new bool[total];
        trechoNorte = new bool[total];
        bfsAnterior = new int[total];

        // Aplica na física qualquer mudança de Transform ainda pendente, para o CheckBox ver os prédios no lugar certo.
        Physics.SyncTransforms();

        // Nós: caixa quadrada centrada no cruzamento.
        for (int iz = 0; iz < zs.Length; iz++)
        {
            for (int ix = 0; ix < xs.Length; ix++)
            {
                Vector3 centro = new Vector3(xs[ix], alturaCentroTeste, zs[iz]);
                Vector3 meiaCaixa = new Vector3(espessuraTeste, meiaAlturaTeste, espessuraTeste);
                noLivre[Indice(ix, iz)] = !TemPredio(centro, meiaCaixa);
            }
        }

        // Trechos: caixa que vai de um nó até o vizinho, com a espessura do teste para os lados.
        // Um trecho só é livre se os dois nós das pontas também forem livres.
        for (int iz = 0; iz < zs.Length; iz++)
        {
            for (int ix = 0; ix < xs.Length; ix++)
            {
                int no = Indice(ix, iz);

                if (ix + 1 < xs.Length)
                {
                    int vizinho = Indice(ix + 1, iz);
                    Vector3 centro = new Vector3((xs[ix] + xs[ix + 1]) * 0.5f, alturaCentroTeste, zs[iz]);
                    Vector3 meiaCaixa = new Vector3((xs[ix + 1] - xs[ix]) * 0.5f, meiaAlturaTeste, espessuraTeste);
                    trechoLeste[no] = noLivre[no] && noLivre[vizinho] && !TemPredio(centro, meiaCaixa);
                }

                if (iz + 1 < zs.Length)
                {
                    int vizinho = Indice(ix, iz + 1);
                    Vector3 centro = new Vector3(xs[ix], alturaCentroTeste, (zs[iz] + zs[iz + 1]) * 0.5f);
                    Vector3 meiaCaixa = new Vector3(espessuraTeste, meiaAlturaTeste, (zs[iz + 1] - zs[iz]) * 0.5f);
                    trechoNorte[no] = noLivre[no] && noLivre[vizinho] && !TemPredio(centro, meiaCaixa);
                }
            }
        }
    }

    /// <summary>
    /// Indica se a caixa encosta em algum colisor sólido da layer dos prédios.
    /// Gatilhos (como os gatilhos em cruz de dano dos prédios) são ignorados. A caixa fica alinhada aos eixos do mundo.
    /// </summary>
    bool TemPredio(Vector3 centro, Vector3 meiaCaixa)
    {
        return Physics.CheckBox(centro, meiaCaixa, Quaternion.identity, camadaPredios, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Copia a lista, ordena do menor para o maior e remove valores repetidos. Lista vazia ou nula vira lista vazia.</summary>
    static float[] OrdenarSemRepeticao(float[] valores)
    {
        List<float> lista = new List<float>();
        if (valores != null)
        {
            lista.AddRange(valores);
        }
        lista.Sort();

        List<float> resultado = new List<float>();
        for (int i = 0; i < lista.Count; i++)
        {
            if (resultado.Count == 0 || !Mathf.Approximately(resultado[resultado.Count - 1], lista[i]))
            {
                resultado.Add(lista[i]);
            }
        }
        return resultado.ToArray();
    }

    /// <summary>Índice do nó da coluna ix (posição em xs) e da linha iz (posição em zs).</summary>
    int Indice(int ix, int iz)
    {
        return iz * xs.Length + ix;
    }

    /// <summary>
    /// Nó livre mais próximo da posição, medindo a distância só no plano XZ (a altura é ignorada).
    /// Retorna -1 se a malha não tiver nenhum nó livre.
    /// </summary>
    public int NoMaisProximo(Vector3 posicao)
    {
        GarantirMontado();

        int melhor = -1;
        float melhorDistancia = float.MaxValue;
        for (int i = 0; i < noLivre.Length; i++)
        {
            if (!noLivre[i])
            {
                continue;
            }

            float dx = xs[i % xs.Length] - posicao.x;
            float dz = zs[i / xs.Length] - posicao.z;
            float distancia = dx * dx + dz * dz;
            if (distancia < melhorDistancia)
            {
                melhorDistancia = distancia;
                melhor = i;
            }
        }
        return melhor;
    }

    /// <summary>Posição do nó no mundo, usando a altura informada em Y (cada objeto mantém a própria altura).</summary>
    public Vector3 PosicaoDoNo(int no, float y)
    {
        GarantirMontado();
        return new Vector3(xs[no % xs.Length], y, zs[no / xs.Length]);
    }

    /// <summary>
    /// Nó vizinho na direção informada, se existir trecho livre até ele. Retorna -1 se não houver trecho,
    /// se o nó estiver na borda da malha ou se a direção for Nenhuma.
    /// </summary>
    public int Vizinho(int no, Direcao direcao)
    {
        GarantirMontado();

        if (no < 0 || no >= noLivre.Length)
        {
            return -1;
        }

        int ix = no % xs.Length;
        int iz = no / xs.Length;

        switch (direcao)
        {
            case Direcao.Leste:
                return trechoLeste[no] ? Indice(ix + 1, iz) : -1;
            case Direcao.Oeste:
                return (ix > 0 && trechoLeste[Indice(ix - 1, iz)]) ? Indice(ix - 1, iz) : -1;
            case Direcao.Norte:
                return trechoNorte[no] ? Indice(ix, iz + 1) : -1;
            case Direcao.Sul:
                return (iz > 0 && trechoNorte[Indice(ix, iz - 1)]) ? Indice(ix, iz - 1) : -1;
            default:
                return -1;
        }
    }

    /// <summary>
    /// Primeira direção do caminho mais curto (em número de trechos) de origem até destino, por busca em largura (BFS).
    /// Retorna Nenhuma se origem e destino forem o mesmo nó, se algum deles for inválido ou se não houver caminho.
    /// Quando há mais de um caminho com o mesmo tamanho, vence o que começa na primeira direção da ordem
    /// Norte, Sul, Leste, Oeste.
    /// </summary>
    public Direcao ProximoPasso(int origem, int destino)
    {
        GarantirMontado();

        if (origem < 0 || destino < 0 || origem >= noLivre.Length || destino >= noLivre.Length || origem == destino)
        {
            return Direcao.Nenhuma;
        }

        // bfsAnterior[i] guarda de qual nó a busca chegou em i; -1 marca nó ainda não visitado.
        for (int i = 0; i < bfsAnterior.Length; i++)
        {
            bfsAnterior[i] = -1;
        }
        bfsAnterior[origem] = origem;
        bfsFila.Clear();
        bfsFila.Enqueue(origem);

        bool achou = false;
        while (bfsFila.Count > 0 && !achou)
        {
            int atual = bfsFila.Dequeue();
            for (int d = 0; d < Direcoes.Length; d++)
            {
                int vizinho = Vizinho(atual, Direcoes[d]);
                if (vizinho == -1 || bfsAnterior[vizinho] != -1)
                {
                    continue;
                }

                bfsAnterior[vizinho] = atual;
                if (vizinho == destino)
                {
                    achou = true;
                    break;
                }
                bfsFila.Enqueue(vizinho);
            }
        }

        if (!achou)
        {
            return Direcao.Nenhuma;
        }

        // Volta do destino pelos "anteriores" até o nó logo depois da origem: esse é o primeiro passo.
        int passo = destino;
        while (bfsAnterior[passo] != origem)
        {
            passo = bfsAnterior[passo];
        }
        return DirecaoEntre(origem, passo);
    }

    /// <summary>Ordem em que o BFS testa as direções.</summary>
    static readonly Direcao[] Direcoes = { Direcao.Norte, Direcao.Sul, Direcao.Leste, Direcao.Oeste };

    /// <summary>Direção de um nó para um vizinho imediato dele.</summary>
    Direcao DirecaoEntre(int de, int para)
    {
        int dx = (para % xs.Length) - (de % xs.Length);
        int dz = (para / xs.Length) - (de / xs.Length);
        if (dx > 0) return Direcao.Leste;
        if (dx < 0) return Direcao.Oeste;
        if (dz > 0) return Direcao.Norte;
        if (dz < 0) return Direcao.Sul;
        return Direcao.Nenhuma;
    }

    /// <summary>Vetor unitário no plano XZ correspondente à direção (zero para Nenhuma).</summary>
    public static Vector3 ParaVetor(Direcao direcao)
    {
        switch (direcao)
        {
            case Direcao.Norte: return Vector3.forward;
            case Direcao.Sul: return Vector3.back;
            case Direcao.Leste: return Vector3.right;
            case Direcao.Oeste: return Vector3.left;
            default: return Vector3.zero;
        }
    }

    /// <summary>Direção contrária (Norte e Sul, Leste e Oeste). Nenhuma continua Nenhuma.</summary>
    public static Direcao Oposta(Direcao direcao)
    {
        switch (direcao)
        {
            case Direcao.Norte: return Direcao.Sul;
            case Direcao.Sul: return Direcao.Norte;
            case Direcao.Leste: return Direcao.Oeste;
            case Direcao.Oeste: return Direcao.Leste;
            default: return Direcao.Nenhuma;
        }
    }

}
