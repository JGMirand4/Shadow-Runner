using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(ShadowHunterSpriteAnimator))]
[RequireComponent(typeof(ShadowHunterCombat))]
public class ShadowHunterController : MonoBehaviour
{
    [Header("Movimento")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckRadius = 0.12f;
    [SerializeField] private float wallCheckDistance = 0.12f;

    [Header("Dash")]
    [SerializeField] private float dashPower = 14f;
    [SerializeField] private float dashTime = 0.28f;
    [SerializeField] private float dashCooldown = 0.8f;
    [SerializeField] private float dashDuracaoMaxima = 0.38f;
    [SerializeField] private float dashRetencaoMomentum = 0.35f;
    [SerializeField] private float dashAtaquePower = 9f;
    [SerializeField] private float distanciaMaximaDashAtaque = 2.6f;

    [Header("Clips - Movimento")]
    [SerializeField] private string clipIdle = "idle";
    [SerializeField] private string clipRun = "run";
    [SerializeField] private string clipJump = "jump";
    [SerializeField] private string clipFall = "fall";
    [SerializeField] private string clipMidAir = "mid-air";
    [SerializeField] private string clipDash = "dash";
    [SerializeField] private string clipDashAlt = "Dash";

    [Header("Clips - Ataque (J)")]
    [SerializeField] private string clipAtaqueFrontal = "attack_3";
    [SerializeField] private string clipAtaqueCima = "attack_1";
    [SerializeField] private string clipAtaqueDash = "attack_2";
    [SerializeField] private string clipAtaqueBaixo = "attack_0";

    [Header("Teclas")]
    [SerializeField] private KeyCode jumpKey = KeyCode.Space;
    [SerializeField] private KeyCode dashKey = KeyCode.LeftShift;
    [SerializeField] private KeyCode attackKey = KeyCode.J;
    [SerializeField] private KeyCode upKey = KeyCode.W;
    [SerializeField] private KeyCode downKey = KeyCode.S;

    [Header("Debug")]
    [SerializeField] private bool permitirPreviewAnimacoes = true;
    [SerializeField] private bool logarMapeamentoPreviewNoStart = true;

    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer spriteRenderer;
    private ShadowHunterSpriteAnimator spriteAnimator;
    private ShadowHunterCombat combat;

    private float moveInput;
    private int facingDirection = 1;
    private bool isGrounded;
    private bool isDashing;
    private bool canDash = true;
    private float proximoDashDisponivel;
    private float originalGravity;
    private Coroutine dashRoutine;

    public bool IsDashing => isDashing;
    public bool DashPronto => canDash && !isDashing;
    public float DashCooldownTotal => dashCooldown;
    public float DashRecargaProgresso
    {
        get
        {
            if (canDash && !isDashing)
                return 1f;

            if (isDashing)
                return 0f;

            float restante = proximoDashDisponivel - Time.time;
            if (restante <= 0f)
                return 1f;

            return Mathf.Clamp01(1f - restante / dashCooldown);
        }
    }
    public int FacingDirection => facingDirection;
    public event Action OnDashStarted;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteAnimator = GetComponent<ShadowHunterSpriteAnimator>();
        combat = GetComponent<ShadowHunterCombat>();

        originalGravity = rb.gravityScale;
        GarantirGroundCheck();
    }

    private void Start()
    {
        if (logarMapeamentoPreviewNoStart)
            LogarMapeamentoPreview();
    }

    private void Update()
    {
        if (combat != null && combat.IsDead)
            return;

        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        if (!isDashing && !(combat != null && combat.IsAttacking))
            moveInput = Input.GetAxisRaw("Horizontal");
        else
            moveInput = 0f;

        AtualizarDirecao();
        ProcessarGameplay();
        ProcessarPreviewAnimacoes();

        if (!spriteAnimator.EstaTocandoAcao)
            AtualizarAnimacaoMovimento();
    }

    private void FixedUpdate()
    {
        if (combat != null && combat.IsDead)
            return;

        if (isDashing)
            return;

        if (combat != null && combat.IsAttacking)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        float velX = moveInput * moveSpeed;

        if (velX != 0f && EstaBloqueadoPorParede(velX))
            velX = 0f;

        rb.linearVelocity = new Vector2(velX, rb.linearVelocity.y);
    }

    private void ProcessarGameplay()
    {
        if (combat != null && combat.IsDead)
            return;

        if (DashAtaquePressionado() && !isDashing && (canDash || (combat != null && combat.IsAttacking)))
        {
            IniciarDashAtaque();
            return;
        }

        if (isDashing)
            return;

        if (combat != null && combat.IsAttacking)
            return;

        if (Input.GetKeyDown(jumpKey) && isGrounded)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

        if (Input.GetKeyDown(dashKey) && canDash)
            IniciarDash();

        if (Input.GetKeyDown(attackKey))
            ExecutarAtaqueJogador();
    }

    private void ExecutarAtaqueJogador()
    {
        bool ataqueParaCima = Input.GetKey(upKey) || Input.GetAxisRaw("Vertical") > 0.5f;
        bool ataqueParaBaixo = Input.GetKey(downKey) || Input.GetAxisRaw("Vertical") < -0.5f;

        if (ataqueParaCima && !ataqueParaBaixo)
        {
            combat?.ExecutarAtaque(
                ResolverClip(clipAtaqueCima, "attack_1"),
                TipoAtaqueShadowHunter.Cima);
        }
        else if (ataqueParaBaixo && !ataqueParaCima)
        {
            combat?.ExecutarAtaque(
                ResolverClip(clipAtaqueBaixo, "attack_0", "down-attack"),
                TipoAtaqueShadowHunter.Baixo);
        }
        else
        {
            combat?.ExecutarAtaque(
                ResolverClip(clipAtaqueFrontal, "attack_3"),
                TipoAtaqueShadowHunter.Frontal);
        }
    }

    private bool DashAtaquePressionado()
    {
        bool jApertou = Input.GetKeyDown(attackKey);
        bool shiftApertou = Input.GetKeyDown(dashKey);
        bool jSegurando = Input.GetKey(attackKey);
        bool shiftSegurando = Input.GetKey(dashKey);

        return (jApertou && shiftSegurando) || (shiftApertou && jSegurando);
    }

    private static readonly KeyCode[] TeclasPreview =
    {
        KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5,
        KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0,
        KeyCode.F1, KeyCode.F2, KeyCode.F3, KeyCode.F4, KeyCode.F5, KeyCode.F6,
        KeyCode.F7, KeyCode.F8, KeyCode.F9, KeyCode.F10, KeyCode.F11, KeyCode.F12,
        KeyCode.Q, KeyCode.E, KeyCode.R, KeyCode.T, KeyCode.Y, KeyCode.I, KeyCode.O, KeyCode.P
    };

    private void ProcessarPreviewAnimacoes()
    {
        if (!permitirPreviewAnimacoes || spriteAnimator == null)
            return;

        if (combat != null && (combat.IsAttacking || combat.IsDead))
            return;

        IReadOnlyList<string> nomes = spriteAnimator.ListarNomes();
        if (nomes.Count == 0)
            return;

        for (int i = 0; i < nomes.Count && i < TeclasPreview.Length; i++)
        {
            if (!Input.GetKeyDown(TeclasPreview[i]))
                continue;

            spriteAnimator.TocarUmaVez(nomes[i]);
            Debug.Log($"[ShadowHunter] Preview: {nomes[i]} ({TeclasPreview[i]})");
        }
    }

    public void ReceberEmpurrao(Vector2 direcao, float forcaHorizontal, float forcaVertical)
    {
        if (isDashing || (combat != null && combat.IsDead))
            return;

        if (Mathf.Abs(direcao.x) < 0.01f)
            direcao.x = facingDirection;

        rb.linearVelocity = new Vector2(
            direcao.normalized.x * forcaHorizontal,
            forcaVertical
        );
    }

    private void LogarMapeamentoPreview()
    {
        IReadOnlyList<string> nomes = spriteAnimator.ListarNomes();
        if (nomes.Count == 0)
        {
            Debug.LogWarning("[ShadowHunter] Nenhum clip carregado.");
            return;
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("[ShadowHunter] Controles: J=frontal | W+J=cima | S+J=baixo | Shift+J=dash+ataque | Shift=dash");
        sb.AppendLine("[ShadowHunter] Preview (alfabetico):");

        for (int i = 0; i < nomes.Count && i < TeclasPreview.Length; i++)
            sb.AppendLine($"  {TeclasPreview[i]} = {nomes[i]}");

        Debug.Log(sb.ToString());
    }

    private string ResolverClip(params string[] candidatos)
    {
        foreach (string nome in candidatos)
        {
            if (!string.IsNullOrWhiteSpace(nome) && spriteAnimator.TemClip(nome))
                return nome;
        }

        return candidatos.Length > 0 ? candidatos[0] : "attack";
    }

    private void AtualizarAnimacaoMovimento()
    {
        if (!isGrounded)
        {
            if (rb.linearVelocity.y < -0.1f)
            {
                if (!spriteAnimator.TocarLoop(ResolverClip(clipFall)))
                    spriteAnimator.TocarLoop(clipMidAir);
            }
            else
            {
                if (!spriteAnimator.TocarLoop(clipJump))
                    spriteAnimator.TocarLoop(clipMidAir);
            }

            return;
        }

        if (Mathf.Abs(moveInput) > 0.01f)
            spriteAnimator.TocarLoop(clipRun);
        else
            spriteAnimator.TocarLoop(clipIdle);
    }

    private void AtualizarDirecao()
    {
        if (moveInput > 0f)
            facingDirection = 1;
        else if (moveInput < 0f)
            facingDirection = -1;

        if (spriteRenderer != null)
            spriteRenderer.flipX = facingDirection < 0;

        combat?.SetFacingDirection(facingDirection);
    }

    private void IniciarDash()
    {
        if (dashRoutine != null)
            StopCoroutine(dashRoutine);

        dashRoutine = StartCoroutine(RotinaDash());
    }

    private void IniciarDashAtaque()
    {
        if (dashRoutine != null)
            StopCoroutine(dashRoutine);

        dashRoutine = StartCoroutine(RotinaDashAtaque());
    }

    private IEnumerator RotinaDash()
    {
        canDash = false;
        isDashing = true;
        OnDashStarted?.Invoke();

        string clipDashUsado = ResolverClip(clipDash, clipDashAlt);
        spriteAnimator.TocarUmaVez(clipDashUsado);

        float duracaoClip = spriteAnimator.CalcularDuracao(clipDashUsado);
        float duracao = dashTime;
        if (duracaoClip > 0f)
            duracao = Mathf.Clamp(duracaoClip, dashTime, dashDuracaoMaxima);

        float gravidadeAntes = rb.gravityScale;
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(dashPower * facingDirection, 0f);

        yield return new WaitForSeconds(duracao);

        rb.gravityScale = gravidadeAntes;
        float velX = rb.linearVelocity.x;
        rb.linearVelocity = new Vector2(velX * dashRetencaoMomentum, rb.linearVelocity.y);
        isDashing = false;
        dashRoutine = null;

        proximoDashDisponivel = Time.time + dashCooldown;
        while (Time.time < proximoDashDisponivel)
            yield return null;
        canDash = true;
    }

    private IEnumerator RotinaDashAtaque()
    {
        if (combat != null && combat.IsAttacking)
            combat.CancelarAtaque();

        canDash = false;
        isDashing = true;
        OnDashStarted?.Invoke();

        string clipAtaque = ResolverClip(clipAtaqueDash, "attack_2");
        float duracao = spriteAnimator.CalcularDuracao(clipAtaque);
        if (duracao <= 0f)
            duracao = 0.42f;

        float gravidadeAntes = rb.gravityScale;
        rb.gravityScale = 0f;

        combat?.ExecutarAtaque(clipAtaque, TipoAtaqueShadowHunter.Dash, 2, ignorarCooldown: true);

        float posicaoInicialX = rb.position.x;
        float tempo = 0f;

        while (tempo < duracao)
        {
            float distancia = Mathf.Abs(rb.position.x - posicaoInicialX);
            if (distancia >= distanciaMaximaDashAtaque)
                break;

            float progresso = duracao > 0f ? tempo / duracao : 1f;
            float velocidade = Mathf.Lerp(dashAtaquePower, 0f, progresso) * facingDirection;
            rb.linearVelocity = new Vector2(velocidade, 0f);

            if (Mathf.Abs(velocidade) > 0.1f && EstaBloqueadoPorParede(velocidade))
                break;

            tempo += Time.deltaTime;
            yield return null;
        }

        rb.gravityScale = gravidadeAntes;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        isDashing = false;
        dashRoutine = null;

        proximoDashDisponivel = Time.time + dashCooldown;
        while (Time.time < proximoDashDisponivel)
            yield return null;
        canDash = true;
    }

    private bool EstaBloqueadoPorParede(float velX)
    {
        if (col == null)
            return false;

        Vector2 dir = velX > 0f ? Vector2.right : Vector2.left;
        Bounds b = col.bounds;
        float dist = b.extents.x + wallCheckDistance;

        return Physics2D.Raycast(new Vector2(b.center.x, b.min.y + 0.05f), dir, dist, groundLayer)
            || Physics2D.Raycast(b.center, dir, dist, groundLayer)
            || Physics2D.Raycast(new Vector2(b.center.x, b.max.y - 0.05f), dir, dist, groundLayer);
    }

    private void GarantirGroundCheck()
    {
        if (groundCheck != null)
            return;

        Transform encontrado = transform.Find("GroundCheck");
        if (encontrado != null)
        {
            groundCheck = encontrado;
            return;
        }

        GameObject go = new GameObject("GroundCheck");
        go.transform.SetParent(transform);
        go.transform.localPosition = new Vector3(0f, -0.05f, 0f);
        groundCheck = go.transform;
    }

    public float AlturaDoPe()
    {
        GarantirGroundCheck();
        return groundCheck.position.y;
    }

    public bool EstaCaindo()
    {
        return rb != null && rb.linearVelocity.y < -0.1f;
    }

    public void QuicarAposPisar()
    {
        if (rb != null)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 0.85f);
    }
}
