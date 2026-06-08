using System;
using System.Collections;
using UnityEngine;

public class Movimento : MonoBehaviour
{
    private float horizontalInput;
    private Rigidbody2D rb;

    [SerializeField] private int velocidade = 5;
    [SerializeField] private Transform peDoPersonagem;
    [SerializeField] private LayerMask chaoLayer;
    [SerializeField] private float raioDeteccaoParede = 0.15f;
    [SerializeField] private string nomeTilemapLimiteEsquerdo = "Cenário Tilemap";
    [SerializeField] private float margemLimiteEsquerdo = 0.2f;

    private bool estaNoChao;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private PlayerCombat playerCombat;
    private AtaqueEspada ataqueEspada;
    private AnimacaoPersonagemPorCodigo animacaoPorCodigo;
    private Renderer tilemapLimiteEsquerdoRenderer;
    private Collider2D personagemCollider;

    [Header("Dash")]
    [SerializeField] private float dashPower = 14f;
    [SerializeField] private float dashTime = 0.15f;
    [SerializeField] private float dashCooldown = 1.5f;
    [SerializeField] private KeyCode dashKey = KeyCode.LeftShift;

    [Header("Acao Especial")]
    [SerializeField] private KeyCode teclaAcaoEspecial = KeyCode.E;
    [SerializeField] private int custoAcaoEspecial = 3;
    [SerializeField] private float raioAcaoEspecial = 2.4f;
    [SerializeField] private float impulsoAcaoEspecial = 8f;
    [SerializeField] private float cooldownAcaoEspecial = 1.2f;

    private int movendoHash = Animator.StringToHash("movendo");
    private int saltandoHash = Animator.StringToHash("saltando");
    private bool temParametroMovendo;
    private bool temParametroSaltando;
    private float proximaAcaoEspecialLiberada;

    private bool controlesBloqueados;
    private bool isDashing;
    private bool canDash = true;
    private float originalGravity;
    private Coroutine dashRoutine;
    private PlayerSounds playerSounds;

    public bool IsDashing => isDashing;
    public event Action OnDashStarted;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        playerCombat = GetComponent<PlayerCombat>();
        ataqueEspada = GetComponent<AtaqueEspada>();
        animacaoPorCodigo = GetComponent<AnimacaoPersonagemPorCodigo>();
        personagemCollider = GetComponent<Collider2D>();
        playerSounds = GetComponent<PlayerSounds>();

        if (rb != null)
            originalGravity = rb.gravityScale;

        temParametroMovendo = HasAnimatorParameter(movendoHash);
        temParametroSaltando = HasAnimatorParameter(saltandoHash);

        GarantirPeDoPersonagem();
        TentarEncontrarTilemapLimiteEsquerdo();
    }

    void Update()
    {
        if (playerCombat != null && playerCombat.IsDead)
            return;

        if (Input.GetKeyDown(KeyCode.F1))
        {
            SetControlesBloqueados(false);
            Debug.Log("Controles do jogador desbloqueados manualmente.");
        }

        GarantirPeDoPersonagem();

        if (isDashing)
        {
            estaNoChao = Physics2D.OverlapCircle(peDoPersonagem.position, 0.2f, chaoLayer);

            if (PodeAtualizarAnimacaoMovimento())
                AtualizarAnimacaoMovimento();

            return;
        }

        if (controlesBloqueados)
        {
            horizontalInput = 0f;

            estaNoChao = Physics2D.OverlapCircle(peDoPersonagem.position, 0.2f, chaoLayer);

            if (PodeAtualizarAnimacaoMovimento())
            {
                AtualizarAnimacaoMovimento();
            }

            return;
        }

        horizontalInput = Input.GetAxis("Horizontal");

        if (playerCombat != null && playerCombat.IsAttacking)
            horizontalInput = 0f;

        if (Input.GetKeyDown(dashKey) && canDash)
            IniciarDash();

        if (Input.GetKeyDown(KeyCode.Space) && estaNoChao)
        {
            rb.AddForce(Vector2.up * 600);
        }

        if (Input.GetKeyDown(teclaAcaoEspecial))
        {
            TentarUsarAcaoEspecial();
        }

        estaNoChao = Physics2D.OverlapCircle(peDoPersonagem.position, 0.2f, chaoLayer);

        if (PodeAtualizarAnimacaoMovimento())
        {
            AtualizarAnimacaoMovimento();
        }

        if (spriteRenderer != null)
        {
            if (horizontalInput > 0)
                spriteRenderer.flipX = false;
            else if (horizontalInput < 0)
                spriteRenderer.flipX = true;
        }
    }

    public void ReceberEmpurrao(Vector2 direcao, float forcaHorizontal, float forcaVertical)
    {
        if (rb == null)
            return;

        direcao.Normalize();

        rb.linearVelocity = Vector2.zero;

        rb.AddForce(
            new Vector2(direcao.x * forcaHorizontal, forcaVertical),
            ForceMode2D.Impulse
        );
    }

    private void FixedUpdate()
    {
        if (playerCombat != null && playerCombat.IsDead)
            return;

        if (isDashing || controlesBloqueados)
        {
            if (!isDashing && rb != null)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            TravarLimiteEsquerdoDoMapa();
            return;
        }

        float velX = horizontalInput * velocidade;

        if (!estaNoChao && velX != 0f)
        {
            Vector2 direcao = velX > 0 ? Vector2.right : Vector2.left;
            float metade = personagemCollider != null ? personagemCollider.bounds.extents.x : 0.2f;
            bool paredeNaFrente = Physics2D.Raycast(transform.position, direcao, metade + raioDeteccaoParede, chaoLayer);
            if (paredeNaFrente)
                velX = 0f;
        }

        if (rb != null)
            rb.linearVelocity = new Vector2(velX, rb.linearVelocity.y);

        float metadeLarguraPersonagem = personagemCollider != null ? personagemCollider.bounds.extents.x : 0f;
        float limiteEsquerdo = tilemapLimiteEsquerdoRenderer.bounds.min.x + metadeLarguraPersonagem + margemLimiteEsquerdo;

        if (transform.position.x >= limiteEsquerdo)
            return;

        transform.position = new Vector2(limiteEsquerdo, transform.position.y);

        TravarLimiteEsquerdoDoMapa();
    }

    public void SetControlesBloqueados(bool bloquear)
    {
        controlesBloqueados = bloquear;

        if (bloquear)
        {
            horizontalInput = 0f;

            if (rb != null)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            if (animator != null && temParametroMovendo)
                animator.SetBool(movendoHash, false);
        }
    }

    private void GarantirPeDoPersonagem()
    {
        if (peDoPersonagem != null)
            return;

        Transform peEncontrado = transform.Find("PeDoPersonagem");

        if (peEncontrado != null)
        {
            peDoPersonagem = peEncontrado;
            return;
        }

        GameObject novoPe = new GameObject("PeDoPersonagem");
        novoPe.transform.SetParent(transform);
        novoPe.transform.localPosition = new Vector3(0f, -0.45f, 0f);
        peDoPersonagem = novoPe.transform;

        Debug.LogWarning("PeDoPersonagem não estava atribuído. Um ponto de pé foi criado automaticamente em " + gameObject.name);
    }

    public bool EstaCaindo()
    {
        if (rb == null)
            return false;

        return rb.linearVelocity.y < -0.1f;
    }

    public float AlturaDoPe()
    {
        GarantirPeDoPersonagem();
        return peDoPersonagem.position.y;
    }

    public void QuicarAposPisar()
    {
        if (rb != null)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 10f);
    }

    void TentarUsarAcaoEspecial()
    {
        if (Time.timeScale == 0f || Time.time < proximaAcaoEspecialLiberada)
            return;

        if (GameManager.Instance == null || !GameManager.Instance.GastarEssencia(custoAcaoEspecial))
            return;

        proximaAcaoEspecialLiberada = Time.time + cooldownAcaoEspecial;

        if (rb != null)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, impulsoAcaoEspecial);

        Collider2D[] alvos = Physics2D.OverlapCircleAll(CentroDoPersonagem(), raioAcaoEspecial);

        foreach (Collider2D alvo in alvos)
        {
            MorcegoController morcego = alvo.GetComponent<MorcegoController>();

            if (morcego == null)
                morcego = alvo.GetComponentInParent<MorcegoController>();

            if (morcego != null)
            {
                morcego.DerrotarPorAcaoEspecial();
                continue;
            }

            MorcegoPatrulhaController morcegoPatrulha = alvo.GetComponent<MorcegoPatrulhaController>();

            if (morcegoPatrulha == null)
                morcegoPatrulha = alvo.GetComponentInParent<MorcegoPatrulhaController>();

            if (morcegoPatrulha != null)
                morcegoPatrulha.ReceberAtaqueEspada();
        }
    }

    private bool PodeAtualizarAnimacaoMovimento()
    {
        bool emAtaque = playerCombat != null && playerCombat.IsAttacking
                     || ataqueEspada != null && ataqueEspada.EstaAtacando;

        return (animator != null || animacaoPorCodigo != null) && !emAtaque;
    }

    private void IniciarDash()
    {
        if (dashRoutine != null)
            StopCoroutine(dashRoutine);

        dashRoutine = StartCoroutine(DashRoutine());
    }

    private IEnumerator DashRoutine()
    {
        canDash = false;
        isDashing = true;
        OnDashStarted?.Invoke();
        playerSounds?.PlayDash();

        int direcao = spriteRenderer != null && spriteRenderer.flipX ? -1 : 1;

        if (horizontalInput != 0f)
            direcao = horizontalInput > 0f ? 1 : -1;

        float gravityBefore = rb != null ? rb.gravityScale : originalGravity;

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = new Vector2(dashPower * direcao, 0f);
        }

        if (animator != null && HasAnimatorParameter(Animator.StringToHash("DashTrigger")))
            animator.SetTrigger("DashTrigger");

        yield return new WaitForSeconds(dashTime);

        if (rb != null)
        {
            rb.gravityScale = gravityBefore;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        isDashing = false;
        dashRoutine = null;

        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }

    private void AtualizarAnimacaoMovimento()
    {
        if (animacaoPorCodigo != null)
        {
            float velocidadeVertical = rb != null ? rb.linearVelocity.y : 0f;
            animacaoPorCodigo.AtualizarMovimento(horizontalInput != 0f, estaNoChao, velocidadeVertical);
        }

        if (temParametroMovendo)
            animator.SetBool(movendoHash, horizontalInput != 0);

        if (temParametroSaltando)
            animator.SetBool(saltandoHash, !estaNoChao);
    }

    private bool HasAnimatorParameter(int parameterHash)
    {
        if (animator == null)
            return false;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == parameterHash)
                return true;
        }

        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(CentroDoPersonagem(), raioAcaoEspecial);
    }

    private Vector2 CentroDoPersonagem()
    {
        if (personagemCollider != null)
            return personagemCollider.bounds.center;

        return transform.position;
    }

    void TentarEncontrarTilemapLimiteEsquerdo()
    {
        GameObject tilemap = GameObject.Find(nomeTilemapLimiteEsquerdo);

        if (tilemap != null)
            tilemapLimiteEsquerdoRenderer = tilemap.GetComponent<Renderer>();
    }

    void TravarLimiteEsquerdoDoMapa()
    {
        if (tilemapLimiteEsquerdoRenderer == null)
            TentarEncontrarTilemapLimiteEsquerdo();

        if (tilemapLimiteEsquerdoRenderer == null)
            return;

        float metadeLarguraPersonagem = personagemCollider != null ? personagemCollider.bounds.extents.x : 0f;
        float limiteEsquerdo = tilemapLimiteEsquerdoRenderer.bounds.min.x + metadeLarguraPersonagem + margemLimiteEsquerdo;

        if (transform.position.x >= limiteEsquerdo)
            return;

        transform.position = new Vector2(limiteEsquerdo, transform.position.y);

        if (rb != null && rb.linearVelocity.x < 0f)
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }
}
