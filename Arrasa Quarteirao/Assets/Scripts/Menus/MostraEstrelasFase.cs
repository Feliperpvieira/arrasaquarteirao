using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fica em cada botão de fase no menu de um mundo (cenas "W1", "W2"...).
/// Descobre o número da fase pelo nome do próprio GameObject, mostra esse número, acende as estrelas
/// salvas por CronometroScript no PlayerPrefs e, ao ser clicado, carrega a cena da fase ("W1-Level 0", por exemplo).
/// </summary>
public class MostraEstrelasFase : MonoBehaviour
{
    //Dados montados a partir do nome da cena e do nome do botão
    /// <summary>Nome da cena atual, que é o código do mundo (por exemplo, "W1").</summary>
    private string codigoDoMundo;
    /// <summary>Número da fase, em texto (por exemplo, "3" ou "12").</summary>
    private string numeroFase;
    /// <summary>Nome da cena da fase que este botão abre.</summary>
    private string nomeDaScene;
    /// <summary>Estrelas salvas para esta fase (0 a 3).</summary>
    private int quantidadeEstrelas;

    /// <summary>Texto do botão que mostra o número da fase.</summary>
    public Text textoNumeroFase;
    /// <summary>Estrelas do botão; ficam desativadas na cena e são ativadas conforme o recorde.</summary>
    public GameObject Estrela1;
    public GameObject Estrela2;
    public GameObject Estrela3;

    /// <summary>
    /// Lê o número da fase pelo nome do botão, busca as estrelas no PlayerPrefs (chave "W#L#")
    /// e ativa as estrelas correspondentes.
    /// </summary>
    void Start()
    {
        codigoDoMundo = SceneManager.GetActiveScene().name; //Pega o nome da Scene (W1, W2...) pra saber qual é o mundo

        // O número da fase começa no caractere de índice 12 do nome do botão.
        // Nome com 14 caracteres: fase de 1 dígito (até 9). Nome com 15 caracteres: fase de 2 dígitos (10 em diante).
        if (gameObject.name.Length == 14)
        {
            numeroFase = gameObject.name[12].ToString();
        }
        else if (gameObject.name.Length == 15)
        {
            numeroFase = gameObject.name[12].ToString() + gameObject.name[13].ToString();
        }
        quantidadeEstrelas = PlayerPrefs.GetInt(codigoDoMundo + "L" + numeroFase);
        nomeDaScene = codigoDoMundo + "-Level " + numeroFase;
        textoNumeroFase.text = numeroFase;

        //Debug.Log(quantidadeEstrelas);

        // Ativa uma estrela para cada estrela conquistada.
        if (quantidadeEstrelas == 3)
        {
            Estrela3.SetActive(true);
        }
        if (quantidadeEstrelas >= 2)
        {
            Estrela2.SetActive(true);
        }
        if (quantidadeEstrelas >= 1)
        {
            Estrela1.SetActive(true);
        }
    }

    /// <summary>Carrega a cena da fase deste botão. Chamado pelo OnClick do botão.</summary>
    public void SelectLevel()
    {
        SceneManager.LoadScene(nomeDaScene);
    }
}
