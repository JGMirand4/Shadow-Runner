using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(50)]
public class PlayerCombat : MonoBehaviour
{
    [Header("Ataque Melee")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackPointOffsetX = 0.65f;
    [SerializeField] private float attackPointOffsetY = 1.5f;
    [SerializeField] private float attackRadius = 0.6f;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private float attackCooldown = 0.4f;
    [SerializeField] private KeyCode attackKey = KeyCode.J;
    [SerializeField] private bool usarAtaqueMelee = false;

    [Header("Combo Melee")]
    [SerializeField] private float comboWindow = 0.5f;
    [SerializeField] private float attackLockDuration = 0.35f;
    [SerializeField] private string attack1TriggerName = "Attack1";
    [SerializeField] private string attack2TriggerName = "Attack2";
    [SerializeField] private string attack3TriggerName = "Attack3";

    [Header("Impacto")]
    [SerializeField] private float knockbackForce = 4f;
    [SerializeField] private float knockbackVerticalBoost = 0.5f;

    [Header("Dash (dano ao colidir)")]
    [SerializeField] private int dashDamage = 1;

    [Header("Vida")]
    [SerializeField] private int maxHealth = 5;
    [SerializeField] private float invulnerabilityDuration = 0.8f;
    [SerializeField] private float deathDelay = 1.2f;
    [SerializeField] private SpriteRenderer visualRenderer;
    [SerializeField] private Color damageFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
    [SerializeField] private float damageFlashInterval = 0.1f;

    [Header("Animator (Blind Huntress)")]
    [SerializeField] private string attackTriggerName = "Attack";
    [SerializeField] private string hurtTriggerName = "Hit";
    [SerializeField] private string deathTriggerName = "Die";

    private Rigidbody2D rb;
    private Animator animator;
    private AnimacaoPersonagemPorCodigo animacaoPorCodigo;
    private Movimento movimento;
    private PlayerMovement playerMovement;
    private AtaqueEspada ataqueEspada;
    private Color originalSpriteColor;
    private int currentHealth;
    private int facingDirection = 1;
    private float nextAttackTime;
    private float invulnerableUntil;
    private Coroutine invulnerabilityRoutine;

    private int comboStep;
    private float comboWindowEnd;
    private bool isAttacking;

    private int attackTriggerHash;
    private int attack1TriggerHash;
    private int attack2TriggerHash;
    private int attack3TriggerHash;
    private int hurtTriggerHash;
    private int deathTriggerHash;
    private HashSet<int> dashHitIds = new HashSet<int>();
    private Coroutine attackLockRoutine;

    public bool UsaAtaqueMelee => usarAtaqueMelee;
    public bool IsAttacking => isAttacking;
    public bool isDashing => (movimento != null && movimento.IsDashing)
                           || (playerMovement != null && playerMovement.IsDashing);
    public bool IsDead { get; private set; }
    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public float HealthPercent => maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
    public bool IsInvulnerable => !IsDead && (isDashing || Time.time < invulnerableUntil);

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        animacaoPorCodigo = GetComponent<AnimacaoPersonagemPorCodigo>();
        movimento = GetComponent<Movimento>();
        playerMovement = GetComponent<PlayerMovement>();
        ataqueEspada = GetComponent<AtaqueEspada>();
        GarantirAttackPoint();
        CacheVisualRenderer();
        SyncCombatReferencesFromAtaqueEspada();
        CacheAnimatorHashes();
        currentHealth = maxHealth;
    }

    private void LateUpdate()
    {
        AtualizarPosicaoAttackPoint();
    }

    private void Start()
    {
        NotifyHealthChanged();

        if (movimento != null)
            movimento.OnDashStarted += HandleDashStarted;

        if (playerMovement != null)
            playerMovement.OnDashStarted += HandleDashStarted;
    }

    private void OnDestroy()
    {
        if (movimento != null)
            movimento.OnDashStarted -= HandleDashStarted;

        if (playerMovement != null)
            playerMovement.OnDashStarted -= HandleDashStarted;
    }

    private void Update()
    {
        if (IsDead)
            return;

        if (comboStep > 0 && Time.time > comboWindowEnd)
            comboStep = 0;

        UpdateFacingDirection();
        TryMeleeComboAttack();
    }

    private void SyncCombatReferencesFromAtaqueEspada()
    {
        if (ataqueEspada == null)
            return;

        if (attackPoint == null)
            attackPoint = ataqueEspada.transform.Find("PontoAtaque");

        if (enemyLayer.value == 0 && ataqueEspada.CamadaInimigos.value != 0)
            enemyLayer = ataqueEspada.CamadaInimigos;
    }

    private void HandleDashStarted()
    {
        dashHitIds.Clear();
    }

    private void CacheVisualRenderer()
    {
        if (visualRenderer == null)
            visualRenderer = GetComponent<SpriteRenderer>();

        if (visualRenderer == null)
            visualRenderer = GetComponentInChildren<SpriteRenderer>();

        if (visualRenderer != null)
            originalSpriteColor = visualRenderer.color;
    }

    private void CacheAnimatorHashes()
    {
        attackTriggerHash = Animator.StringToHash(attackTriggerName);
        attack1TriggerHash = Animator.StringToHash(attack1TriggerName);
        attack2TriggerHash = Animator.StringToHash(attack2TriggerName);
        attack3TriggerHash = Animator.StringToHash(attack3TriggerName);
        hurtTriggerHash = Animator.StringToHash(hurtTriggerName);
        deathTriggerHash = Animator.StringToHash(deathTriggerName);
    }

    private void GarantirAttackPoint()
    {
        if (attackPoint != null)
            return;

        Transform pontoEncontrado = transform.Find("AttackPoint");

        if (pontoEncontrado == null)
            pontoEncontrado = transform.Find("PontoAtaque");

        if (pontoEncontrado == null)
            pontoEncontrado = transform.Find("FirePoint");

        if (pontoEncontrado != null)
        {
            attackPoint = pontoEncontrado;
            return;
        }

        GameObject novoPonto = new GameObject("AttackPoint");
        novoPonto.transform.SetParent(transform);
        novoPonto.transform.localPosition = new Vector3(attackPointOffsetX, attackPointOffsetY, 0f);
        attackPoint = novoPonto.transform;
    }

    private void AtualizarPosicaoAttackPoint()
    {
        if (attackPoint == null)
            return;

        float offsetX = Mathf.Abs(attackPointOffsetX);
        if (offsetX < 0.01f)
            offsetX = 0.65f;

        attackPoint.localPosition = new Vector3(
            facingDirection < 0 ? -offsetX : offsetX,
            attackPointOffsetY,
            0f
        );
    }

    private Vector2 GetAttackWorldPosition()
    {
        if (attackPoint != null)
            return attackPoint.position;

        float offsetX = Mathf.Abs(attackPointOffsetX);
        return new Vector2(
            transform.position.x + offsetX * facingDirection,
            transform.position.y + attackPointOffsetY
        );
    }

    private void UpdateFacingDirection()
    {
        if (playerMovement != null)
        {
            facingDirection = playerMovement.FacingDirection;
            return;
        }

        float horizontal = Input.GetAxisRaw("Horizontal");

        if (horizontal > 0f)
            facingDirection = 1;
        else if (horizontal < 0f)
            facingDirection = -1;
        else if (visualRenderer != null)
            facingDirection = visualRenderer.flipX ? -1 : 1;
    }

    private void TryMeleeComboAttack()
    {
        if (!usarAtaqueMelee)
            return;

        if (!Input.GetMouseButtonDown(0) && !Input.GetKeyDown(attackKey))
            return;

        if (comboStep == 0 && Time.time < nextAttackTime)
            return;

        int nextStep = comboStep + 1;

        if (nextStep > 3)
            nextStep = 1;

        ExecuteComboAttack(nextStep);

        comboStep = nextStep;
        comboWindowEnd = Time.time + comboWindow;

        if (nextStep >= 3)
        {
            comboStep = 0;
            nextAttackTime = Time.time + attackCooldown;
        }
    }

    private void ExecuteComboAttack(int step)
    {
        isAttacking = true;
        TriggerComboAnimation(step);
        ApplyMeleeHits(step);

        if (attackLockRoutine != null)
            StopCoroutine(attackLockRoutine);

        attackLockRoutine = StartCoroutine(ReleaseAttackLock());
    }

    private IEnumerator ReleaseAttackLock()
    {
        yield return new WaitForSeconds(attackLockDuration);
        isAttacking = false;
        attackLockRoutine = null;
    }

    private void TriggerComboAnimation(int step)
    {
        if (animacaoPorCodigo != null && animacaoPorCodigo.UsaAnimacaoPorCodigo)
        {
            animacaoPorCodigo.TocarAtaqueCombo(step);
            return;
        }

        if (animator != null && playerMovement != null)
            animator.SetFloat("DirectionX", playerMovement.FacingDirection);

        int triggerHash = step switch
        {
            1 => attack1TriggerHash,
            2 => attack2TriggerHash,
            3 => attack3TriggerHash,
            _ => attackTriggerHash
        };

        string fallbackName = step switch
        {
            1 => attack1TriggerName,
            2 => attack2TriggerName,
            3 => attack3TriggerName,
            _ => attackTriggerName
        };

        if (!TriggerAnimator(triggerHash, fallbackName))
            TriggerAnimator(attackTriggerHash, attackTriggerName);
    }

    private void ApplyMeleeHits(int step)
    {
        Vector2 hitPosition = GetAttackWorldPosition();

        Collider2D[] hits = enemyLayer.value == 0
            ? Physics2D.OverlapCircleAll(hitPosition, attackRadius)
            : Physics2D.OverlapCircleAll(hitPosition, attackRadius, enemyLayer);

        HashSet<GameObject> alreadyHit = new HashSet<GameObject>();

        foreach (Collider2D hit in hits)
        {
            if (hit == null)
                continue;

            GameObject root = hit.attachedRigidbody != null
                ? hit.attachedRigidbody.gameObject
                : hit.transform.root.gameObject;

            if (!alreadyHit.Add(root))
                continue;

            ProcessEnemyHit(hit, attackDamage, step);
        }
    }

    private void ProcessEnemyHit(Collider2D hit, int damage, int comboStepForKnockback)
    {
        MorcegoPatrulhaController bat = hit.GetComponent<MorcegoPatrulhaController>()
                                     ?? hit.GetComponentInParent<MorcegoPatrulhaController>();
        if (bat != null)
        {
            bat.ReceberAtaqueEspada();
            ApplyKnockback(hit);
            return;
        }

        MorcegoController morcego = hit.GetComponent<MorcegoController>()
                                 ?? hit.GetComponentInParent<MorcegoController>();
        if (morcego != null)
        {
            morcego.ReceberAtaqueEspada();
            ApplyKnockback(hit);
            return;
        }

        ShadowCreatureAI enemy = hit.GetComponent<ShadowCreatureAI>()
                              ?? hit.GetComponentInParent<ShadowCreatureAI>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
            ApplyKnockback(hit, comboStepForKnockback);
        }
    }

    private void ApplyKnockback(Collider2D hit, int comboMultiplier = 1)
    {
        Rigidbody2D enemyRb = hit.attachedRigidbody;

        if (enemyRb == null)
            enemyRb = hit.GetComponent<Rigidbody2D>() ?? hit.GetComponentInParent<Rigidbody2D>();

        if (enemyRb == null)
            return;

        Vector2 knockDirection = new Vector2(facingDirection, knockbackVerticalBoost).normalized;
        float scaledForce = knockbackForce * (1f + (comboMultiplier - 1) * 0.15f);

        enemyRb.linearVelocity = new Vector2(enemyRb.linearVelocity.x, enemyRb.linearVelocity.y);
        enemyRb.AddForce(knockDirection * scaledForce, ForceMode2D.Impulse);
    }

    public void TakeDamage(int damage)
    {
        if (IsInvulnerable || damage <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);
        invulnerableUntil = Time.time + invulnerabilityDuration;

        if (animacaoPorCodigo != null && animacaoPorCodigo.UsaAnimacaoPorCodigo)
            animacaoPorCodigo.TocarHit();
        else
            TriggerAnimator(hurtTriggerHash);
        StartInvulnerabilityFeedback();
        NotifyHealthChanged();

        if (currentHealth <= 0)
            BeginDeathSequence();
    }

    public void MorrerPorLimbo()
    {
        if (IsDead)
            return;

        currentHealth = 0;
        BeginDeathSequence();
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0)
            return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        NotifyHealthChanged();
    }

    private void BeginDeathSequence()
    {
        if (IsDead)
            return;

        IsDead = true;
        isAttacking = false;
        comboStep = 0;

        if (invulnerabilityRoutine != null)
        {
            StopCoroutine(invulnerabilityRoutine);
            invulnerabilityRoutine = null;
        }

        RestoreSpriteColor();
        if (animacaoPorCodigo != null && animacaoPorCodigo.UsaAnimacaoPorCodigo)
            animacaoPorCodigo.TocarMorte();
        else
            TriggerAnimator(deathTriggerHash);

        foreach (Collider2D collider in GetComponents<Collider2D>())
            if (collider.isTrigger) collider.enabled = false;

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;

        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        yield return new WaitForSeconds(deathDelay);

        if (GameManager.Instance != null)
            GameManager.Instance.EncerrarJogo();
    }

    private void StartInvulnerabilityFeedback()
    {
        if (invulnerabilityRoutine != null)
            StopCoroutine(invulnerabilityRoutine);

        invulnerabilityRoutine = StartCoroutine(InvulnerabilityFeedbackRoutine());
    }

    private IEnumerator InvulnerabilityFeedbackRoutine()
    {
        if (visualRenderer == null)
            yield break;

        while (Time.time < invulnerableUntil && !IsDead)
        {
            visualRenderer.color = damageFlashColor;
            yield return new WaitForSeconds(damageFlashInterval);
            visualRenderer.color = originalSpriteColor;
            yield return new WaitForSeconds(damageFlashInterval);
        }

        invulnerabilityRoutine = null;
        RestoreSpriteColor();
    }

    private void RestoreSpriteColor()
    {
        if (visualRenderer != null)
            visualRenderer.color = originalSpriteColor;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isDashing) DashHitEnemy(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (isDashing) DashHitEnemy(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDashing) DashHitEnemy(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (isDashing) DashHitEnemy(collision.collider);
    }

    private void DashHitEnemy(Collider2D other)
    {
        if (IsDead) return;
        if (!dashHitIds.Add(other.GetInstanceID())) return;

        MorcegoPatrulhaController bat = other.GetComponent<MorcegoPatrulhaController>()
                                     ?? other.GetComponentInParent<MorcegoPatrulhaController>();
        if (bat != null) { bat.ReceberAtaqueEspada(); return; }

        ShadowCreatureAI shadow = other.GetComponent<ShadowCreatureAI>()
                               ?? other.GetComponentInParent<ShadowCreatureAI>();
        if (shadow != null)
        {
            shadow.TakeDamage(dashDamage);
            ApplyKnockback(other, 2);
        }
    }

    private bool TriggerAnimator(int triggerHash, string fallbackStateName = "")
    {
        if (animator == null)
            return false;

        if (HasAnimatorParameter(triggerHash))
        {
            animator.SetTrigger(triggerHash);
            return true;
        }

        return TryCrossFadeState(fallbackStateName, 0f);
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

    private bool TryCrossFadeState(string stateName, float transitionDuration)
    {
        if (animator == null || string.IsNullOrEmpty(stateName))
            return false;

        int stateHash = Animator.StringToHash(stateName);
        int baseLayerStateHash = Animator.StringToHash("Base Layer." + stateName);

        if (animator.HasState(0, stateHash))
        {
            animator.CrossFade(stateHash, transitionDuration, 0);
            return true;
        }

        if (animator.HasState(0, baseLayerStateHash))
        {
            animator.CrossFade(baseLayerStateHash, transitionDuration, 0);
            return true;
        }

        return false;
    }

    private void NotifyHealthChanged()
    {
        GameManager.Instance?.AtualizarVidaJogador(currentHealth, maxHealth);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(GetAttackWorldPosition(), attackRadius);
    }
}
