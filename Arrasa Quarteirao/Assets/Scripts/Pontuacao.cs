using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


/// <summary>
/// Guarda e exibe a pontuação da fase.
/// A pontuação atual fica em <see cref="score"/> (static), somada por MonstroScript (cada batida),
/// PrediosScript (bônus de prédio destruído) e QuarteiraoPontos (bônus de quarteirão). A meta para vencer
/// é definida no Inspector e copiada para <see cref="scoreVitoriaStatic"/>, que CronometroScript compara para declarar a vitória.
/// </summary>
public class Pontuacao : MonoBehaviour
{
    /// <summary>Pontuação atual da partida. Zerada no Start de cada fase.</summary>
    public static int score;
    /// <summary>Pontos necessários para vencer a fase. Definido no Inspector.</summary>
    public int scoreVitoria;
    /// <summary>Cópia estática de scoreVitoria, para leitura por outros scripts.</summary>
    public static int scoreVitoriaStatic;
    public TMP_Text scoreText; //Pontuação do jogador
    public TMP_Text scoreVitoriaText; //Pontuação para vencer a fase

    /// <summary>Zera a pontuação e publica a meta da fase.</summary>
    void Start()
    {
        score = 0; //Zera a contagem no início de cada partida
        scoreVitoriaStatic = scoreVitoria; //Não é o ideal, mas foi a solução simples que funcionou: precisa ser static pra acessar em outros arquivos, mas campos static não aparecem no Inspector do Unity
    }

    /// <summary>Atualiza os textos de pontuação atual e de meta ("/meta") a cada frame.</summary>
    public void Update()
    {
        scoreText.text = score.ToString();
        scoreVitoriaText.text = "/" + scoreVitoria.ToString();
    }

    /// <summary>
    /// Sem uso: nenhum código desta classe chama este método privado. Cria state2 na posição de state1
    /// (sem copiar a rotação) e destrói state1, como PrediosScript.Replace.
    /// </summary>
    void Replace(GameObject state1, GameObject state2)
    {
        Instantiate(state2, state1.transform.position, Quaternion.identity);
        Destroy(state1);
    }
}
