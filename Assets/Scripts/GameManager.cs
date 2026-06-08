using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [SerializeField] private GameObject personagemPrefab;
    [SerializeField] private Transform spawnPoint;

    [Header("HUD")]
    [SerializeField] private TMP_Text pontuacaoTexto;
    [SerializeField] private TMP_Text essenciaTexto;
    [SerializeField] private TMP_Text ondasTexto;
    [SerializeField] private TMP_Text vidaTexto;
    [SerializeField] private TMP_Text resumoGameOverTexto;

    public float TempoDejogo { get; private set; }
    public int Pontuacao { get; private set; }
    public int Essencia { get; private set; }
    public int MorcegosDerrotados { get; private set; }
    public int OndaAtual { get; private set; } = 1;
    public Transform JogadorAtual { get; private set; }

    private HealthBar healthBar;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            OcultarTextosLegados();
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        GameObject hudGO = new GameObject("[HUD]");
        DontDestroyOnLoad(hudGO);
        healthBar = hudGO.AddComponent<HealthBar>();

        OcultarTextosLegados();
        SpawnarPersonagem();
        AtualizarHUD();
    }

    void Update()
    {
        TempoDejogo += Time.deltaTime;
    }

    void SpawnarPersonagem()
    {
        if (personagemPrefab == null)
        {
            Debug.LogError("GameManager: personagemPrefab não foi atribuído no Inspector.");
            return;
        }

        Vector3 posicaoSpawn = spawnPoint != null ? spawnPoint.position : Vector3.zero;

        GameObject personagemInstanciado = Instantiate(
            personagemPrefab,
            posicaoSpawn,
            Quaternion.identity
        );

        JogadorAtual = personagemInstanciado.transform;
        Debug.Log($"[GameManager] Personagem spawnou em {posicaoSpawn}. JogadorAtual: {JogadorAtual.name}");
    }

    public void ReiniciarJogo()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void EncerrarJogo()
    {
        Debug.Log("[GameManager] EncerrarJogo chamado — personagem morreu.");
        AtualizarResumoGameOver();
        MenuController.Instance?.MostrarGameOver();
    }

    public void RegistrarMorcegoDerrotado(int pontosRecebidos, int essenciaRecebida)
    {
        MorcegosDerrotados++;
        Pontuacao += pontosRecebidos;
        Essencia += essenciaRecebida;
        AtualizarHUD();
    }

    public void RegistrarNovaOnda(int novaOnda)
    {
        OndaAtual = Mathf.Max(1, novaOnda);

        if (OndaAtual > 1)
        {
            Pontuacao += 150;
            Essencia += 1;
        }

        AtualizarHUD();
    }

    public void RemoverPontos(int pontosPerdidos)
    {
        Pontuacao -= pontosPerdidos;

        if (Pontuacao < 0)
            Pontuacao = 0;

        AtualizarHUD();
    }

    public bool GastarEssencia(int custo)
    {
        if (Essencia < custo)
            return false;

        Essencia -= custo;
        AtualizarHUD();
        return true;
    }

    public void AtualizarVidaJogador(int vidaAtual, int vidaMaxima)
    {
        if (vidaTexto != null)
            vidaTexto.text = $"Vida: {vidaAtual}/{vidaMaxima}";

        healthBar?.UpdateHealth(vidaAtual, vidaMaxima);
    }

    void AtualizarHUD()
    {
        if (JogadorAtual == null)
            return;

        ShadowHunterCombat shadowCombat = JogadorAtual.GetComponent<ShadowHunterCombat>();
        if (shadowCombat != null)
        {
            AtualizarVidaJogador(shadowCombat.CurrentHealth, shadowCombat.MaxHealth);
            return;
        }

        PlayerCombat playerCombat = JogadorAtual.GetComponent<PlayerCombat>();
        if (playerCombat != null)
            AtualizarVidaJogador(playerCombat.CurrentHealth, playerCombat.MaxHealth);
    }

    void AtualizarResumoGameOver()
    {
        if (resumoGameOverTexto == null)
            return;

        resumoGameOverTexto.text =
            $"Morcegos derrotados: {MorcegosDerrotados}\n" +
            $"Tempo sobrevivido: {TempoDejogo:F1}s";
    }

    private void OcultarTextosLegados()
    {
        DestruirSeExistir(pontuacaoTexto);
        DestruirSeExistir(essenciaTexto);
        DestruirSeExistir(ondasTexto);
        DestruirSeExistir(vidaTexto);

        DestruirObjetoPorNome("TextoPontuacao");
        DestruirObjetoPorNome("TextoEssencia");
        DestruirObjetoPorNome("TextoOndas");
        DestruirObjetoPorNome("TextoVida");
    }

    private static void DestruirSeExistir(TMP_Text texto)
    {
        if (texto != null)
            Destroy(texto.gameObject);
    }

    private static void DestruirObjetoPorNome(string nome)
    {
        GameObject obj = GameObject.Find(nome);
        if (obj != null)
            Destroy(obj);
    }
}