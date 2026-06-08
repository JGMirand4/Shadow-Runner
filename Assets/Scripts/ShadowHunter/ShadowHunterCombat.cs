using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum TipoAtaqueShadowHunter
{
    Frontal,
    Cima,
    Baixo,
    Dash
}

public class ShadowHunterCombat : MonoBehaviour
{
    [Header("Ataque")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackPointOffsetX = 0.38f;
    [SerializeField] private float attackPointOffsetY = 0.55f;
    [SerializeField] private float attackRadius = 1.55f;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private float attackCooldown = 0.4f;
    [SerializeField] private float knockbackForce = 4f;
    [SerializeField] private float intervaloVerificacaoDano = 0.1f;
    [SerializeField] private float intervaloEntreHitsMesmoAlvo = 0.18f;

    [Header("Hitbox por tipo")]
    [SerializeField] private float offsetCimaY = 0.9f;
    [SerializeField] private float raioCima = 1.35f;
    [SerializeField] private float offsetBaixoY = -0.85f;
    [SerializeField] private float raioBaixo = 1.5f;
    [SerializeField] private float offsetDashX = 0.25f;
    [SerializeField] private float raioDash = 1.45f;

    [Header("Dash")]
    [SerializeField] private int dashDamage = 1;

    [Header("Audio")]
    [SerializeField] private AudioClip somAtaque;
    [SerializeField] private float volumeSomAtaque = 0.9f;

    [Header("Animacoes de Reacao")]
    [SerializeField] private string clipHit = "hit";
    [SerializeField] private string clipDeath = "death";

    [Header("Vida")]
    [SerializeField] private int maxHealth = 5;
    [SerializeField] private float invulnerabilityDuration = 0.8f;
    [SerializeField] private float deathDelay = 1.2f;
    [SerializeField] private bool sincronizarMorteComAnimacao = true;
    [SerializeField] private SpriteRenderer visualRenderer;
    [SerializeField] private Color damageFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
    [SerializeField] private float damageFlashInterval = 0.1f;

    private Rigidbody2D rb;
    private ShadowHunterController controller;
    private ShadowHunterSpriteAnimator spriteAnimator;
    private AudioSource audioSource;

    private int currentHealth;
    private int facingDirection = 1;
    private float nextAttackTime;
    private float invulnerableUntil;
    private bool isAttacking;
    private TipoAtaqueShadowHunter tipoAtaqueAtual;
    private Coroutine invulnerabilityRoutine;
    private Coroutine rotinaHitboxes;
    private HashSet<int> dashHitIds = new HashSet<int>();

    public bool IsDead { get; private set; }
    public bool IsAttacking => isAttacking;
    public bool isDashing => controller != null && controller.IsDashing;
    public bool IsInvulnerable => !IsDead && (isDashing || Time.time < invulnerableUntil);
    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public float HealthPercent => maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        controller = GetComponent<ShadowHunterController>();
        spriteAnimator = GetComponent<ShadowHunterSpriteAnimator>();

        if (visualRenderer == null)
            visualRenderer = GetComponent<SpriteRenderer>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

#if UNITY_EDITOR
        if (somAtaque == null)
            somAtaque = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/espada_sound.mp3");
#endif

        GarantirAttackPoint();
        currentHealth = maxHealth;
    }

    private void Start()
    {
        GameManager.Instance?.AtualizarVidaJogador(currentHealth, maxHealth);

        if (controller != null)
            controller.OnDashStarted += LimparDashHits;
    }

    private void OnDestroy()
    {
        if (controller != null)
            controller.OnDashStarted -= LimparDashHits;

        if (rotinaHitboxes != null)
            StopCoroutine(rotinaHitboxes);
    }

    private void LimparDashHits()
    {
        dashHitIds.Clear();
    }

    private void LateUpdate()
    {
        AtualizarPosicaoAttackPoint();
    }

    public void SetFacingDirection(int direction)
    {
        facingDirection = direction >= 0 ? 1 : -1;
    }

    public void CancelarAtaque()
    {
        if (rotinaHitboxes != null)
        {
            StopCoroutine(rotinaHitboxes);
            rotinaHitboxes = null;
        }

        isAttacking = false;
        tipoAtaqueAtual = TipoAtaqueShadowHunter.Frontal;
    }

    public bool ExecutarAtaque(string nomeClip, TipoAtaqueShadowHunter tipo, int passo = 1, bool ignorarCooldown = false)
    {
        if (IsDead)
            return false;

        if (tipo != TipoAtaqueShadowHunter.Dash && isAttacking)
            return false;

        if (!ignorarCooldown && Time.time < nextAttackTime)
            return false;

        tipoAtaqueAtual = tipo;
        bool bloqueiaMovimento = tipo != TipoAtaqueShadowHunter.Dash;

        if (bloqueiaMovimento)
            isAttacking = true;

        nextAttackTime = Time.time + attackCooldown;

        spriteAnimator?.TocarUmaVez(nomeClip);
        TocarSomAtaque();

        float duracao = spriteAnimator != null ? spriteAnimator.CalcularDuracao(nomeClip) : 0.35f;
        duracao = Mathf.Max(0.3f, duracao);

        if (rotinaHitboxes != null)
        {
            StopCoroutine(rotinaHitboxes);
            rotinaHitboxes = null;
            isAttacking = false;
        }

        rotinaHitboxes = StartCoroutine(RotinaHitboxesAtaque(passo, duracao, bloqueiaMovimento));

        return true;
    }

    private IEnumerator RotinaHitboxesAtaque(int passo, float duracao, bool bloqueiaMovimento)
    {
        Dictionary<GameObject, float> proximoHitPorAlvo = new Dictionary<GameObject, float>();
        float intervalo = Mathf.Max(0.05f, intervaloVerificacaoDano);
        float tempo = 0f;

        while (tempo < duracao)
        {
            AplicarDanoMelee(passo, proximoHitPorAlvo);
            yield return new WaitForSeconds(intervalo);
            tempo += intervalo;
        }

        if (bloqueiaMovimento)
        {
            isAttacking = false;
            tipoAtaqueAtual = TipoAtaqueShadowHunter.Frontal;
        }

        rotinaHitboxes = null;
    }

    private void TocarSomAtaque()
    {
        if (somAtaque == null || audioSource == null)
            return;

        audioSource.PlayOneShot(somAtaque, volumeSomAtaque);
    }

    private void AplicarDanoMelee(int passo, Dictionary<GameObject, float> proximoHitPorAlvo = null)
    {
        Vector2 posicao = ObterPosicaoAtaque();
        float raio = ObterRaioAtaque();

        ContactFilter2D filtro = new ContactFilter2D();
        filtro.useLayerMask = true;
        filtro.useTriggers = true;
        filtro.layerMask = enemyLayer.value == 0 ? Physics2D.AllLayers : enemyLayer;

        List<Collider2D> resultados = new List<Collider2D>(8);
        Physics2D.OverlapCircle(posicao, raio, filtro, resultados);
        Collider2D[] hits = resultados.ToArray();

        float agora = Time.time;

        foreach (Collider2D hit in hits)
        {
            if (hit == null)
                continue;

            GameObject raiz = hit.attachedRigidbody != null
                ? hit.attachedRigidbody.gameObject
                : hit.transform.root.gameObject;

            if (proximoHitPorAlvo != null)
            {
                if (proximoHitPorAlvo.TryGetValue(raiz, out float proximoHit) && agora < proximoHit)
                    continue;

                proximoHitPorAlvo[raiz] = agora + intervaloEntreHitsMesmoAlvo;
            }

            ProcessarHit(hit, passo);
        }
    }

    private void ProcessarHit(Collider2D hit, int passo)
    {
        MorcegoPatrulhaController morcego = hit.GetComponent<MorcegoPatrulhaController>()
            ?? hit.GetComponentInParent<MorcegoPatrulhaController>();
        if (morcego != null) { morcego.ReceberAtaqueEspada(); AplicarKnockback(hit, passo); return; }

        MorcegoController tutorial = hit.GetComponent<MorcegoController>()
            ?? hit.GetComponentInParent<MorcegoController>();
        if (tutorial != null) { tutorial.ReceberAtaqueEspada(); AplicarKnockback(hit, passo); return; }

        ShadeflitController shadeflit = hit.GetComponent<ShadeflitController>()
            ?? hit.GetComponentInParent<ShadeflitController>();
        if (shadeflit != null) { shadeflit.ReceberAtaqueEspada(); AplicarKnockback(hit, passo); return; }

        ShadowCreatureAI criatura = hit.GetComponent<ShadowCreatureAI>()
            ?? hit.GetComponentInParent<ShadowCreatureAI>();
        if (criatura != null)
        {
            criatura.TakeDamage(attackDamage);
            AplicarKnockback(hit, passo);
        }
    }

    private void AplicarKnockback(Collider2D hit, int passo)
    {
        Rigidbody2D alvo = hit.attachedRigidbody ?? hit.GetComponent<Rigidbody2D>() ?? hit.GetComponentInParent<Rigidbody2D>();
        if (alvo == null)
            return;

        Vector2 dir = tipoAtaqueAtual switch
        {
            TipoAtaqueShadowHunter.Cima => new Vector2(facingDirection * 0.35f, 0.85f).normalized,
            TipoAtaqueShadowHunter.Baixo => new Vector2(facingDirection * 0.5f, -0.75f).normalized,
            _ => new Vector2(facingDirection, 0.15f).normalized
        };

        alvo.AddForce(dir * knockbackForce * (1f + (passo - 1) * 0.1f), ForceMode2D.Impulse);
    }

    public void TakeDamage(int damage)
    {
        if (IsInvulnerable || IsDead || damage <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);
        invulnerableUntil = Time.time + invulnerabilityDuration;

        TocarClipReacao(clipHit);
        IniciarFeedbackInvulnerabilidade();
        GameManager.Instance?.AtualizarVidaJogador(currentHealth, maxHealth);

        if (currentHealth <= 0)
            IniciarMorte();
    }

    public void MorrerPorLimbo()
    {
        if (IsDead)
            return;

        currentHealth = 0;
        IniciarMorte();
    }

    private void IniciarMorte()
    {
        if (IsDead)
            return;

        IsDead = true;
        isAttacking = false;

        if (rotinaHitboxes != null)
        {
            StopCoroutine(rotinaHitboxes);
            rotinaHitboxes = null;
        }

        if (spriteAnimator != null)
            spriteAnimator.PermitirRetornoIdle = false;

        TocarClipReacao(clipDeath);

        foreach (Collider2D col in GetComponents<Collider2D>())
            if (col.isTrigger) col.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
        }

        StartCoroutine(RotinaMorte());
    }

    private IEnumerator RotinaMorte()
    {
        float espera = deathDelay;

        if (sincronizarMorteComAnimacao && spriteAnimator != null)
        {
            float duracaoClip = spriteAnimator.CalcularDuracao(clipDeath);
            if (duracaoClip > 0f)
                espera = Mathf.Max(espera, duracaoClip);
        }

        yield return new WaitForSeconds(espera);
        GameManager.Instance?.EncerrarJogo();
    }

    private void TocarClipReacao(string clip)
    {
        if (spriteAnimator == null || string.IsNullOrEmpty(clip))
            return;

        spriteAnimator.PermitirRetornoIdle = false;
        spriteAnimator.TocarUmaVez(clip);
    }

    private void IniciarFeedbackInvulnerabilidade()
    {
        if (invulnerabilityRoutine != null)
            StopCoroutine(invulnerabilityRoutine);

        invulnerabilityRoutine = StartCoroutine(RotinaFeedbackInvulnerabilidade());
    }

    private IEnumerator RotinaFeedbackInvulnerabilidade()
    {
        if (visualRenderer == null)
            yield break;

        Color corOriginal = visualRenderer.color;
        float fim = invulnerableUntil;

        while (Time.time < fim)
        {
            visualRenderer.color = damageFlashColor;
            yield return new WaitForSeconds(damageFlashInterval);
            visualRenderer.color = corOriginal;
            yield return new WaitForSeconds(damageFlashInterval);
        }

        visualRenderer.color = corOriginal;
        invulnerabilityRoutine = null;
    }

    private void GarantirAttackPoint()
    {
        if (attackPoint != null)
            return;

        Transform existente = transform.Find("AttackPoint");
        if (existente != null)
        {
            attackPoint = existente;
            return;
        }

        GameObject go = new GameObject("AttackPoint");
        go.transform.SetParent(transform);
        attackPoint = go.transform;
        AtualizarPosicaoAttackPoint();
    }

    private void AtualizarPosicaoAttackPoint()
    {
        if (attackPoint == null)
            return;

        float offsetY = tipoAtaqueAtual switch
        {
            TipoAtaqueShadowHunter.Cima => offsetCimaY,
            TipoAtaqueShadowHunter.Baixo => offsetBaixoY,
            _ => attackPointOffsetY
        };
        float offsetX = tipoAtaqueAtual == TipoAtaqueShadowHunter.Dash
            ? attackPointOffsetX + offsetDashX
            : attackPointOffsetX;

        attackPoint.localPosition = new Vector3(offsetX * facingDirection, offsetY, 0f);
    }

    private Vector2 ObterPosicaoAtaque()
    {
        if (attackPoint != null)
            return attackPoint.position;

        float offsetY = tipoAtaqueAtual switch
        {
            TipoAtaqueShadowHunter.Cima => offsetCimaY,
            TipoAtaqueShadowHunter.Baixo => offsetBaixoY,
            _ => attackPointOffsetY
        };
        float offsetX = tipoAtaqueAtual == TipoAtaqueShadowHunter.Dash
            ? attackPointOffsetX + offsetDashX
            : attackPointOffsetX;

        return (Vector2)transform.position + new Vector2(offsetX * facingDirection, offsetY);
    }

    private float ObterRaioAtaque()
    {
        return tipoAtaqueAtual switch
        {
            TipoAtaqueShadowHunter.Cima => raioCima,
            TipoAtaqueShadowHunter.Baixo => raioBaixo,
            TipoAtaqueShadowHunter.Dash => raioDash,
            _ => attackRadius
        };
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(ObterPosicaoAtaque(), ObterRaioAtaque());
    }
#endif
}
