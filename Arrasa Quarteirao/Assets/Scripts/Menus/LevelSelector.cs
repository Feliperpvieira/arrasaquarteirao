using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Controla o menu de fases de um mundo (cenas "W1", "W2"...).
/// Libera os botões até a fase alcançada ("levelAtual-W#", salvo por CronometroScript.Vitoria), bloqueia as
/// seguintes, deixa selecionado o botão da próxima fase a jogar e soma as estrelas do mundo. O total fica em
/// <see cref="totalEstrelasMundo"/>, que MenuInicial também lê.
/// </summary>
public class LevelSelector : MonoBehaviour
{
	/// <summary>Texto que mostra o total de estrelas do mundo.</summary>
	public TMP_Text numeroEstrelas;
	/// <summary>Nome da cena atual, usado como código do mundo (por exemplo, "W1").</summary>
	private string codigoDoMundo;
	/// <summary>Botões das fases, em ordem: o índice 0 é a fase 0.</summary>
	public Button[] levelButtons;

	/// <summary>Soma das estrelas de todas as fases do mundo. Static para ser lido por MenuInicial.</summary>
	public static int totalEstrelasMundo;

	/// <summary>Índice da fase mais avançada liberada: as fases de 0 até ele ficam disponíveis.</summary>
	private int levelReached;

	/// <summary>
	/// Lê o PlayerPrefs uma vez ao abrir a cena: libera e bloqueia os botões, seleciona o botão da fase atual
	/// e soma o total de estrelas do mundo. O progresso só muda dentro das fases, então não precisa ser relido a cada frame.
	/// </summary>
	void Start()
	{
		totalEstrelasMundo = 0;
		codigoDoMundo = SceneManager.GetActiveScene().name;

		levelReached = PlayerPrefs.GetInt("levelAtual-" + codigoDoMundo);

		for (int i = 0; i < levelButtons.Length; i++)
		{
			if (i == levelReached)
			{
				levelButtons[i].Select(); //Destaca o botão da fase atual (também serve de ponto de partida para navegar com teclado ou controle)
			}
			if (i > levelReached)
			{
				levelButtons[i].interactable = false; //Bloqueia as fases seguintes à que você alcançou
			}
			totalEstrelasMundo = totalEstrelasMundo + PlayerPrefs.GetInt(codigoDoMundo + "L" + i); //Contabiliza o total de estrelas do mundo
		}
		numeroEstrelas.text = totalEstrelasMundo.ToString();
	}

	/// <summary>
	/// Se nenhum botão estiver selecionado (por exemplo, depois de um clique em área vazia), seleciona de novo o
	/// botão da fase atual, para que o teclado ou o controle sempre tenham um ponto de partida.
	/// Só age quando a seleção foi perdida, para não impedir a navegação entre os botões pelas setas.
	/// </summary>
	void Update()
	{
		if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != null)
		{
			return;
		}
		if (levelReached >= 0 && levelReached < levelButtons.Length)
		{
			levelButtons[levelReached].Select();
		}
	}

	/// <summary>Carrega a cena com o nome informado. Pode ser ligado ao OnClick de um botão, passando o nome da cena.</summary>
	public void SelectScene(string levelName)
	{
		SceneManager.LoadScene(levelName);
	}

}
