using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(ShadowHunterSpriteAnimator))]
public class ShadeflitController : MonoBehaviour
{
    [Header("Movimento")]
    [SerializeField] private float velocidadePatrulha = 2.2f;
    [SerializeField] private float velocidadePerseguicao = 3.4f;
    [SerializeField] private int direcaoInicial = -1;
    [SerializeField] private float distanciaPatrulha = 2.5f;
    [SerializeField] private float atrasoInicio = 0.5f;

    [Header("Combate")]
    [SerializeField] private float distanciaDeteccao = 5f;
    [SerializeField] private float distanciaLeash = 9f;
    [SerializeField] private int pontosAoEncostarNoPlayer = 20;
    [SerializeField] private int pontosBaseAoMatar = 120;
    [SerializeField] private int multiplicadorPontosAoMatar = 2;
    [SerializeField] private int essenciaAoMatar = 1;
    [SerializeField] private float forcaEmpurraoHorizontal = 6f;
    [SerializeField] private float forcaEmpurraoVertical = 3f;
    [SerializeField] private float cooldownDanoPlayer = 0.8f;
    [SerializeField] private float tempoParaDestruir = 0.3f;

    [Header("Deteccao")]
    [SerializeField] private Transform detectorParede;
    [SerializeField] private float distanciaVerificacaoBorda = 0.55f;
    [SerializeField] private float margemDirecaoPerseguicao = 0.1f;
    [SerializeField] private float alturaMaximaDegrau = 0.12f;
    [SerializeField] private float cooldownVirada = 0.4f;
    [SerializeField] private LayerMask camadaChao = 64;

    [Header("Animacao")]
    [SerializeField] private string clipIdle = "idle";
    [SerializeField] private string clipRun = "run";

    [Header("Visual / Colisao")]
    [SerializeField] private float escalaVisual = 4f;

    private static PhysicsMaterial2D materialSemAtrito;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private ShadowHunterSpriteAnimator spriteAnimator;
    private BoxCollider2D colisorPes;
    private Collider2D hurtbox;

    private Transform jogador;
    private int direcaoAtual;
    private float xInicial;
    private Vector3 posicaoBase;
    private bool morto;
    private bool ativo;
    private float proximoDanoLiberado;
    private float proximaViradaPermitida;

    private enum Estado { Patrulha, Perseguindo, Retornando }
    private Estado estado = Estado.Patrulha;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteAnimator = GetComponent<ShadowHunterSpriteAnimator>();
        ConfigurarColisores();

        direcaoAtual = direcaoInicial >= 0 ? 1 : -1;
        xInicial = transform.position.x;
        GarantirDetectorParede();
    }

    private IEnumerator Start()
    {
        if (rb != null)
            rb.bodyType = RigidbodyType2D.Kinematic;

        yield return new WaitForFixedUpdate();
        yield return null;
        yield return new WaitForFixedUpdate();

        AplicarPosicaoNoChao();

        yield return new WaitUntil(() =>
            MenuController.Instance == null || MenuController.Instance.JogoIniciado);
        yield return new WaitForSeconds(atrasoInicio);

        AplicarPosicaoNoChao();

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.position = transform.position;
            rb.linearVelocity = Vector2.zero;
        }

        posicaoBase = transform.position;
        xInicial = transform.position.x;
        BuscarJogador();
        ativo = true;
        spriteAnimator?.TocarLoop(clipIdle);
    }

    private void FixedUpdate()
    {
        if (!ativo || morto)
            return;

        if (jogador == null)
            BuscarJogador();

        AtualizarEstado();
        AplicarMovimento();
        ImpedirSubidaEmParedes();
        CorrigirAfundamentoNoChao();
        SepararDoJogador();
        AjustarColisaoComJogador();
        TentarDanoPorProximidade();
        AtualizarVisual();
    }

    private void AtualizarEstado()
    {
        if (jogador == null)
        {
            estado = Estado.Patrulha;
            return;
        }

        float distancia = Vector2.Distance(transform.position, jogador.position);

        switch (estado)
        {
            case Estado.Patrulha:
                if (distancia <= distanciaDeteccao)
                    estado = Estado.Perseguindo;
                break;

            case Estado.Perseguindo:
                if (distancia > distanciaLeash)
                    estado = Estado.Retornando;
                break;

            case Estado.Retornando:
                if (Vector2.Distance(transform.position, posicaoBase) < 0.2f)
                {
                    estado = Estado.Patrulha;
                    direcaoAtual = direcaoInicial >= 0 ? 1 : -1;
                }
                break;
        }
    }

    private void AplicarMovimento()
    {
        float velX = 0f;

        switch (estado)
        {
            case Estado.Patrulha:
                if (!DetectarSubidaBloqueada(direcaoAtual))
                    velX = direcaoAtual * velocidadePatrulha;
                if (Mathf.Abs(transform.position.x - xInicial) >= distanciaPatrulha)
                    Virar();
                if (DetectarBorda(direcaoAtual))
                    Virar();
                break;

            case Estado.Perseguindo:
                if (jogador != null)
                {
                    AtualizarDirecaoPerseguicao();
                    float distX = Mathf.Abs(jogador.position.x - transform.position.x);
                    bool jogadorAbaixo = jogador.position.y < ObterAlturaPe() - 0.8f;
                    bool subidaBloqueada = DetectarSubidaBloqueada(direcaoAtual);

                    if (distX > margemDirecaoPerseguicao && !subidaBloqueada)
                    {
                        if (DetectarBorda(direcaoAtual) && jogadorAbaixo)
                            velX = 0f;
                        else if (DetectarBorda(direcaoAtual))
                            Virar();
                        else
                            velX = direcaoAtual * velocidadePerseguicao;
                    }
                }
                break;

            case Estado.Retornando:
                AtualizarDirecaoRetorno();
                if (DetectarBorda(direcaoAtual))
                    Virar();
                else if (!DetectarSubidaBloqueada(direcaoAtual))
                    velX = direcaoAtual * velocidadePatrulha;
                break;
        }

        rb.linearVelocity = new Vector2(velX, rb.linearVelocity.y);
    }

    private void AtualizarVisual()
    {
        if (spriteRenderer != null)
            spriteRenderer.flipX = direcaoAtual < 0;

        bool correndo = Mathf.Abs(rb.linearVelocity.x) > 0.15f;
        if (spriteAnimator == null)
            return;

        if (correndo)
            spriteAnimator.TocarLoop(clipRun);
        else
            spriteAnimator.TocarLoop(clipIdle);
    }

    private void Virar()
    {
        if (Time.time < proximaViradaPermitida)
            return;

        proximaViradaPermitida = Time.time + cooldownVirada;
        direcaoAtual *= -1;
    }

    private void AtualizarDirecaoPerseguicao()
    {
        if (jogador == null)
            return;

        float diffX = jogador.position.x - transform.position.x;
        if (Mathf.Abs(diffX) < margemDirecaoPerseguicao)
            return;

        direcaoAtual = diffX > 0f ? 1 : -1;
    }

    private void AtualizarDirecaoRetorno()
    {
        float diffX = posicaoBase.x - transform.position.x;
        if (Mathf.Abs(diffX) < 0.1f)
            return;

        direcaoAtual = diffX > 0f ? 1 : -1;
    }

    private bool DetectarBorda(int direcao)
    {
        if (colisorPes == null || direcao == 0)
            return false;

        Bounds pes = colisorPes.bounds;
        float yProbe = pes.min.y + 0.1f;
        Vector2 origemCentro = new Vector2(pes.center.x, yProbe);
        float frenteX = direcao > 0 ? pes.max.x + 0.12f : pes.min.x - 0.12f;
        Vector2 origemFrente = new Vector2(frenteX, yProbe);

        RaycastHit2D chaoCentro = Physics2D.Raycast(origemCentro, Vector2.down, distanciaVerificacaoBorda, camadaChao);
        RaycastHit2D chaoFrente = Physics2D.Raycast(origemFrente, Vector2.down, distanciaVerificacaoBorda, camadaChao);

        return chaoCentro.collider != null && chaoFrente.collider == null;
    }

    private float ObterAlturaPe()
    {
        if (spriteRenderer != null && spriteRenderer.sprite != null)
            return spriteRenderer.bounds.min.y;

        if (colisorPes != null)
            return colisorPes.bounds.min.y;

        return transform.position.y;
    }

    private void BuscarJogador()
    {
        if (GameManager.Instance != null && GameManager.Instance.JogadorAtual != null)
        {
            jogador = GameManager.Instance.JogadorAtual;
            return;
        }

        GameObject obj = GameObject.FindGameObjectWithTag("Player");
        if (obj != null)
            jogador = obj.transform;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (morto)
            return;

        if (collision.collider.CompareTag("Player")
            && PodeCausarDanoAoPlayer(collision.collider))
            VerificarContatoComPlayer(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (morto)
            return;

        if (collision.collider.CompareTag("Player")
            && PodeCausarDanoAoPlayer(collision.collider))
            VerificarContatoComPlayer(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (morto)
            return;

        if (other.CompareTag("Projetil"))
        {
            Destroy(other.gameObject);
            ReceberAtaqueEspada();
        }
    }

    private void VerificarContatoComPlayer(Collider2D playerCollider)
    {
        ShadowHunterController shadowCtrl = playerCollider.GetComponent<ShadowHunterController>()
            ?? playerCollider.GetComponentInParent<ShadowHunterController>();
        if (shadowCtrl != null && shadowCtrl.IsDashing)
        {
            ReceberAtaqueEspada();
            return;
        }

        ShadowHunterCombat shadowCombat = playerCollider.GetComponent<ShadowHunterCombat>()
            ?? playerCollider.GetComponentInParent<ShadowHunterCombat>();
        if (shadowCombat != null && shadowCombat.isDashing)
        {
            ReceberAtaqueEspada();
            return;
        }

        BaterNoPlayer(playerCollider);
    }

    private void BaterNoPlayer(Collider2D playerCollider)
    {
        if (Time.time < proximoDanoLiberado)
            return;

        proximoDanoLiberado = Time.time + cooldownDanoPlayer;
        GameManager.Instance?.RemoverPontos(pontosAoEncostarNoPlayer);

        ShadowHunterCombat shadowCombat = playerCollider.GetComponent<ShadowHunterCombat>()
            ?? playerCollider.GetComponentInParent<ShadowHunterCombat>();
        if (shadowCombat != null)
            shadowCombat.TakeDamage(1);
        else
            playerCollider.GetComponent<PlayerCombat>()?.TakeDamage(1);

        Vector2 dir = playerCollider.transform.position - transform.position;
        if (Mathf.Abs(dir.x) < 0.01f)
            dir.x = direcaoAtual;

        ShadowHunterController movimento = playerCollider.GetComponent<ShadowHunterController>()
            ?? playerCollider.GetComponentInParent<ShadowHunterController>();
        movimento?.ReceberEmpurrao(dir, forcaEmpurraoHorizontal, forcaEmpurraoVertical);
    }

    public void ReceberAtaqueEspada()
    {
        if (morto)
            return;

        GameManager.Instance?.RegistrarMorcegoDerrotado(
            pontosBaseAoMatar * multiplicadorPontosAoMatar,
            essenciaAoMatar);
        Morrer();
    }

    private void Morrer()
    {
        morto = true;
        rb.linearVelocity = Vector2.zero;
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
            c.enabled = false;
        if (spriteRenderer != null)
            spriteRenderer.color = new Color(0.5f, 0.2f, 0.2f, 1f);

        Destroy(gameObject, tempoParaDestruir);
    }

    private static bool EstaNaLayer(int layer, LayerMask layerMask)
        => (layerMask.value & (1 << layer)) != 0;

    private void GarantirDetectorParede()
    {
        if (detectorParede != null)
            return;

        Transform existente = transform.Find("WallCheck");
        if (existente != null)
        {
            detectorParede = existente;
            return;
        }

        GameObject go = new GameObject("WallCheck");
        go.transform.SetParent(transform);
        go.transform.localPosition = new Vector3(0.35f, 0.05f, 0f);
        detectorParede = go.transform;
    }

    private void ConfigurarColisores()
    {
        transform.localScale = Vector3.one * escalaVisual;

        foreach (CircleCollider2D circulo in GetComponents<CircleCollider2D>())
            Destroy(circulo);

        colisorPes = GetComponent<BoxCollider2D>();
        if (colisorPes == null)
            colisorPes = gameObject.AddComponent<BoxCollider2D>();

        colisorPes.isTrigger = false;
        colisorPes.size = new Vector2(0.58f, 0.12f);
        colisorPes.offset = new Vector2(0.22f, 0.06f);
        colisorPes.sharedMaterial = ObterMaterialSemAtrito();

        Transform hurtboxTransform = transform.Find("Hurtbox");
        if (hurtboxTransform == null)
        {
            GameObject hurtboxGO = new GameObject("Hurtbox");
            hurtboxGO.transform.SetParent(transform);
            hurtboxGO.transform.localPosition = Vector3.zero;
            hurtboxGO.transform.localScale = Vector3.one;
            hurtboxTransform = hurtboxGO.transform;
        }

        hurtboxTransform.gameObject.layer = gameObject.layer;
        hurtboxTransform.gameObject.tag = "Inimigo";

        BoxCollider2D hurtboxBox = hurtboxTransform.GetComponent<BoxCollider2D>();
        if (hurtboxBox == null)
            hurtboxBox = hurtboxTransform.gameObject.AddComponent<BoxCollider2D>();

        hurtboxBox.isTrigger = true;
        hurtboxBox.size = new Vector2(0.72f, 0.95f);
        hurtboxBox.offset = new Vector2(0.28f, 0.48f);
        hurtbox = hurtboxBox;

        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = 10;
    }

    private bool PodeCausarDanoAoPlayer(Collider2D playerCollider)
        => InimigoContatoUtil.PodeCausarDanoCorpoACorpo(colisorPes, hurtbox, playerCollider);

    private void TentarDanoPorProximidade()
    {
        if (estado != Estado.Perseguindo || jogador == null)
            return;

        Collider2D playerCol = jogador.GetComponent<Collider2D>();
        if (playerCol == null || !PodeCausarDanoAoPlayer(playerCol))
            return;

        VerificarContatoComPlayer(playerCol);
    }

    private void AplicarPosicaoNoChao()
    {
        TerrenoAlinhamento.AlinharNoChao(transform, spriteRenderer, colisorPes, 30f, 0.08f);
        if (rb != null)
        {
            rb.position = transform.position;
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void CorrigirAfundamentoNoChao()
    {
        float afundamento = TerrenoAlinhamento.ObterDistanciaPeAoChao(transform, spriteRenderer, colisorPes);
        if (afundamento >= -0.05f)
            return;

        float correcao = -afundamento;
        Vector3 pos = transform.position;
        pos.y += correcao;
        transform.position = pos;

        if (rb != null)
        {
            rb.position = pos;
            if (rb.linearVelocity.y < 0f)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        }
    }

    private void AjustarColisaoComJogador()
    {
        if (colisorPes == null || jogador == null)
            return;

        Collider2D playerCol = jogador.GetComponent<Collider2D>();
        if (playerCol == null)
            return;

        bool jogadorAcima = playerCol.bounds.min.y > colisorPes.bounds.max.y + 0.35f
            && Mathf.Abs(playerCol.bounds.center.x - colisorPes.bounds.center.x)
                < colisorPes.bounds.extents.x + playerCol.bounds.extents.x + 0.2f;

        Physics2D.IgnoreCollision(colisorPes, playerCol, jogadorAcima);
    }

    private void SepararDoJogador()
    {
        if (colisorPes == null || hurtbox == null || jogador == null)
            return;

        Collider2D playerCol = jogador.GetComponent<Collider2D>();
        if (playerCol == null || !InimigoContatoUtil.EstaNoMesmoNivel(colisorPes, playerCol))
            return;

        if (!hurtbox.bounds.Intersects(playerCol.bounds))
            return;

        float overlapX = (colisorPes.bounds.extents.x + playerCol.bounds.extents.x)
            - Mathf.Abs(playerCol.bounds.center.x - colisorPes.bounds.center.x);
        if (overlapX <= 0.04f)
            return;

        float empurra = overlapX * 0.55f + 0.03f;
        float sinal = transform.position.x <= jogador.position.x ? -1f : 1f;
        Vector3 pos = transform.position;
        pos.x += sinal * empurra;
        transform.position = pos;
        rb.position = pos;
    }

    private bool DetectarSubidaBloqueada(int direcao)
    {
        if (colisorPes == null || direcao == 0)
            return false;

        float peY = ObterAlturaPe();
        Bounds pes = colisorPes.bounds;
        float frenteX = direcao > 0 ? pes.max.x + 0.1f : pes.min.x - 0.1f;

        Vector2 origemDegrau = new Vector2(frenteX, peY + 0.35f);
        RaycastHit2D chaoFrente = Physics2D.Raycast(origemDegrau, Vector2.down, 0.75f, camadaChao);
        if (chaoFrente.collider != null)
        {
            float degrau = chaoFrente.point.y - peY;
            if (degrau > alturaMaximaDegrau && degrau < 1.6f)
                return true;
        }

        Vector2 origemParede = new Vector2(frenteX, peY + 0.45f);
        RaycastHit2D parede = Physics2D.Raycast(origemParede, new Vector2(direcao, 0f), 0.28f, camadaChao);
        return parede.collider != null && Mathf.Abs(parede.normal.x) > 0.45f;
    }

    private void ImpedirSubidaEmParedes()
    {
        if (colisorPes == null || rb.linearVelocity.y <= 0.1f)
            return;

        if (!DetectarSubidaBloqueada(direcaoAtual))
            return;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
    }

    private static PhysicsMaterial2D ObterMaterialSemAtrito()
    {
        if (materialSemAtrito == null)
        {
            materialSemAtrito = new PhysicsMaterial2D("ShadeflitSemAtrito")
            {
                friction = 0f,
                bounciness = 0f
            };
        }

        return materialSemAtrito;
    }
}
