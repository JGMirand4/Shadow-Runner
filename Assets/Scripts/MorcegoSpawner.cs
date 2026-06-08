using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MorcegoSpawner : MonoBehaviour
{
    [SerializeField] private GameObject morcegoPrefab;

    [Header("Tela de Missao Completa")]
    [SerializeField] private GameObject painelMissionComplete;
    [SerializeField] private bool pausarJogoAoCompletar = true;
    [SerializeField] private string textoMissionComplete = "MISSION ONE\nCOMPLETE";
    [SerializeField] private float duracaoAnimacaoMensagem = 1.2f;
    [SerializeField] private Vector2 posicaoInicialMensagem = new Vector2(0f, -220f);
    [SerializeField] private Vector2 posicaoFinalMensagem = new Vector2(0f, 80f);

    [Header("Posicoes dos Morcegos")]
    [SerializeField] private Vector2 posicaoMorcego1 = new Vector2(4f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego2 = new Vector2(9f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego3 = new Vector2(14f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego4 = new Vector2(19f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego5 = new Vector2(24f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego6 = new Vector2(29f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego7 = new Vector2(34f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego8 = new Vector2(39f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego9 = new Vector2(44f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego10 = new Vector2(49f, -0.2f);

    [SerializeField] private Vector2 posicaoMorcego11 = new Vector2(54f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego12 = new Vector2(59f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego13 = new Vector2(64f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego14 = new Vector2(69f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego15 = new Vector2(74f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego16 = new Vector2(79f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego17 = new Vector2(84f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego18 = new Vector2(89f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego19 = new Vector2(94f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego20 = new Vector2(99f, -0.2f);

    [SerializeField] private Vector2 posicaoMorcego21 = new Vector2(104f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego22 = new Vector2(109f, -0.2f);
    [SerializeField] private Vector2 posicaoMorcego23 = new Vector2(114f, -0.2f);

    private readonly List<GameObject> morcegosCriados = new List<GameObject>();

    public int InimigosRestantes
    {
        get
        {
            morcegosCriados.RemoveAll(morcego => morcego == null);
            return morcegosCriados.Count;
        }
    }
    void Start()
    {
        Time.timeScale = 1f;

        if (painelMissionComplete != null)
            painelMissionComplete.SetActive(false);

        if (morcegoPrefab == null)
        {
            Debug.LogWarning("[MorcegoSpawner] Prefab do morcego nao configurado.");
            return;
        }

        StartCoroutine(SpawnarMorcegosAposFisica());
    }

    private IEnumerator SpawnarMorcegosAposFisica()
    {
        yield return new WaitForFixedUpdate();
        Physics2D.SyncTransforms();

        Vector2[] posicoes = ObterPosicoesMorcegos();
        GameManager.Instance?.RegistrarNovaOnda(posicoes.Length);

        foreach (Vector2 posicao in posicoes)
            CriarMorcego(posicao);
    }

    private Vector2[] ObterPosicoesMorcegos()
    {
        float[] posicoesX = { 14f, 24f, 34f, 44f, 70f, 92f };
        Vector2[] posicoes = new Vector2[posicoesX.Length];

        for (int i = 0; i < posicoesX.Length; i++)
        {
            float x = posicoesX[i];
            float y = TerrenoAlinhamento.ObterAlturaVoo(x, 2.2f, 1.4f);
            posicoes[i] = new Vector2(x, y);
        }

        return posicoes;
    }

    private void CriarMorcego(Vector2 posicao)
    {
        GameObject novoMorcego = Instantiate(morcegoPrefab, posicao, Quaternion.identity);
        novoMorcego.name = "Morcego_Inimigo";
        morcegosCriados.Add(novoMorcego);
    }

}
