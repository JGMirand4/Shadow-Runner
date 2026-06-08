using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

public class MorcegoPatrulhaController : MonoBehaviour
{
    [Header("Movimento")]
    [SerializeField] private float velocidade = 2f;
    [SerializeField] private int direcaoInicial = -1;
    [SerializeField] private float distanciaPatrulhaHorizontal = 2.5f;
    [SerializeField] private float atrasoInicio = 2f;

    [Header("Perseguição")]
    [SerializeField] private float distanciaDeteccao = 6f;
    [SerializeField] private float distanciaLeash = 12f;
    [SerializeField] private float velocidadePerseguicao = 4f;
    [SerializeField] private float alturaOffsetPerseguicao = 0.5f;

    [Header("Altura (patrulha)")]
    [SerializeField] private bool alinharAlturaComJogador = true;
    [SerializeField] private float alturaVooPadrao = 2.2f;
    [SerializeField] private float alturaMinimaAcimaDoChao = 1.4f;
    [SerializeField] private float offsetAlturaJogador = -0.45f;

    [Header("Detecção de Parede")]
    [SerializeField] private Transform detectorParede;
    [SerializeField] private float distanciaDeteccaoParede = 0.25f;
    [SerializeField] private LayerMask camadaParedeOuTilemap;

    [Header("Pontuação")]
    [SerializeField] private int pontosAoEncostarNoPlayer = 25;
    [SerializeField] private int pontosPerdidosAoBaterSemMatar = 40;
    [SerializeField] private int pontosBaseAoMatar = 100;
    [SerializeField] private int multiplicadorPontosAoMatar = 3;
    [SerializeField] private int essenciaAoMatar = 1;

    [Header("Empurrão no Player")]
    [SerializeField] private float forcaEmpurraoHorizontal = 7f;
    [SerializeField] private float forcaEmpurraoVertical = 4f;
    [SerializeField] private float cooldownDanoPlayer = 0.8f;

    [Header("Morte")]
    [SerializeField] private float tempoParaDestruir = 0.25f;

    [Header("Gerador de Morcegos no Tilemap")]
    [SerializeField] private bool usarComoGerador = false;
    [SerializeField] private bool gerarAoIniciar = true;
    [SerializeField] private bool limparGeradosAoIniciar = true;
    [SerializeField] private MorcegoPatrulhaController prefabMorcego;
    [SerializeField] private Tilemap cenarioTilemap;
    [SerializeField] private int quantidadeDeMorcegos = 8;
    [SerializeField] private float alturaAcimaDoChao = 2.2f;
    [SerializeField] private int margemEsquerdaEmTiles = 5;
    [SerializeField] private int margemDireitaEmTiles = 5;
    [SerializeField] private float variacaoAltura = 0.6f;
    [SerializeField] private string nomeContainerGerados = "Morcegos Gerados";

    private enum Estado { Patrulha, Perseguindo, Retornando }

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Collider2D col;
    private Transform jogador;

    private Estado estado = Estado.Patrulha;
    private int direcaoAtual;
    private float xInicial;
    private Vector3 posicaoBase;
    private bool morto;
    private bool ativo;
    private bool alturaAlinhada;
    private float proximoDanoLiberado;
    private bool configuradoComoGerado;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();

        direcaoAtual = direcaoInicial >= 0 ? 1 : -1;
        xInicial = transform.position.x;

        if (!usarComoGerador)
        {
            GarantirDetectorParede();
            AtualizarVisual();
        }
    }

    private IEnumerator Start()
    {
        if (usarComoGerador)
        {
            if (gerarAoIniciar)
                GerarMorcegosAoLongoDoTilemap();
            yield break;
        }

        TentarAlinharAlturaComJogador();

        yield return new WaitUntil(() =>
            MenuController.Instance == null || MenuController.Instance.JogoIniciado);
        yield return new WaitForSeconds(atrasoInicio);

        posicaoBase = transform.position;
        BuscarJogador();
        ativo = true;
    }

    private void BuscarJogador()
    {
        if (GameManager.Instance != null && GameManager.Instance.JogadorAtual != null)
        {
            jogador = GameManager.Instance.JogadorAtual;
            return;
        }
        GameObject obj = GameObject.FindGameObjectWithTag("Player");
        if (obj != null) jogador = obj.transform;
    }

    private void FixedUpdate()
    {
        if (usarComoGerador || morto || !ativo) return;

        if (!alturaAlinhada)
            TentarAlinharAlturaComJogador();

        if (jogador == null)
            BuscarJogador();

        AtualizarEstado();

        switch (estado)
        {
            case Estado.Patrulha:    ExecutarPatrulha();    break;
            case Estado.Perseguindo: ExecutarPerseguicao(); break;
            case Estado.Retornando:  ExecutarRetorno();     break;
        }

        LimitarAlturaMinima();
    }

    private void AtualizarEstado()
    {
        if (jogador == null) return;

        float distancia = Vector2.Distance(transform.position, jogador.position);

        switch (estado)
        {
            case Estado.Patrulha:
                if (distancia <= distanciaDeteccao)
                    IniciarPerseguicao();
                break;

            case Estado.Perseguindo:
                if (distancia > distanciaLeash)
                    IniciarRetorno();
                break;

            case Estado.Retornando:
                float distBase = Vector2.Distance(transform.position, posicaoBase);
                if (distBase < 0.3f)
                    IniciarPatrulha();
                else if (distancia <= distanciaDeteccao)
                    IniciarPerseguicao();
                break;
        }
    }

    private void IniciarPerseguicao()
    {
        estado = Estado.Perseguindo;
        if (rb != null) rb.gravityScale = 0f;
    }

    private void IniciarRetorno()
    {
        estado = Estado.Retornando;
    }

    private void IniciarPatrulha()
    {
        estado = Estado.Patrulha;
        xInicial = transform.position.x;
        posicaoBase = transform.position;
        if (rb != null) rb.gravityScale = 0f;
    }

    private void ExecutarPatrulha()
    {
        VerificarLimiteDaPatrulha();
        Patrulhar();
        VerificarParede();
    }

    private void ExecutarPerseguicao()
    {
        if (jogador == null) return;

        float alvoY = jogador.position.y + alturaOffsetPerseguicao;
        float minY = ObterAlturaMinimaPermitida();
        alvoY = Mathf.Max(alvoY, minY);

        Vector2 alvo = new Vector2(jogador.position.x, alvoY);

        Vector2 direcao = (alvo - (Vector2)transform.position).normalized;
        rb.linearVelocity = direcao * velocidadePerseguicao;

        float dirX = direcao.x >= 0 ? 1f : -1f;
        if (spriteRenderer != null)
            spriteRenderer.flipX = dirX < 0f;
    }

    private void ExecutarRetorno()
    {
        Vector2 direcao = ((Vector2)posicaoBase - (Vector2)transform.position).normalized;
        rb.linearVelocity = direcao * velocidade;

        if (spriteRenderer != null)
            spriteRenderer.flipX = direcao.x < 0f;
    }

    // ── Patrulha original ──────────────────────────────────────────────────

    public void GerarMorcegosAoLongoDoTilemap()
    {
        if (!usarComoGerador) return;

        if (prefabMorcego == null)
        {
            Debug.LogWarning("[SpawnerMorcego] Prefab Morcego não preenchido.", this);
            return;
        }

        if (cenarioTilemap == null)
        {
            Debug.LogWarning("[SpawnerMorcego] Cenario Tilemap não preenchido.", this);
            return;
        }

        if (quantidadeDeMorcegos <= 0) return;

        Transform container = PrepararContainerGerados();
        BoundsInt bounds = cenarioTilemap.cellBounds;

        int inicioX = bounds.xMin + margemEsquerdaEmTiles;
        int fimX    = bounds.xMax - margemDireitaEmTiles;

        if (fimX <= inicioX) { inicioX = bounds.xMin; fimX = bounds.xMax; }

        for (int i = 0; i < quantidadeDeMorcegos; i++)
        {
            float t = quantidadeDeMorcegos == 1 ? 0.5f : i / (float)(quantidadeDeMorcegos - 1);
            int cellX = Mathf.RoundToInt(Mathf.Lerp(inicioX, fimX, t));

            if (!TentarEncontrarPontoNoChao(cellX, bounds, out Vector3 posicaoBase))
                continue;

            float variacao = variacaoAltura > 0f ? Random.Range(-variacaoAltura, variacaoAltura) : 0f;
            Vector3 posicaoMorcego = posicaoBase + Vector3.up * (alturaAcimaDoChao + variacao);

            MorcegoPatrulhaController morcego = Instantiate(prefabMorcego, posicaoMorcego, Quaternion.identity, container);
            morcego.ConfigurarComoMorcegoGerado(i);
        }
    }

    private Transform PrepararContainerGerados()
    {
        Transform container = transform.Find(nomeContainerGerados);

        if (container == null)
        {
            GameObject novoContainer = new GameObject(nomeContainerGerados);
            novoContainer.transform.SetParent(transform);
            novoContainer.transform.localPosition = Vector3.zero;
            container = novoContainer.transform;
        }

        if (limparGeradosAoIniciar)
        {
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Transform filho = container.GetChild(i);
                if (Application.isPlaying) Destroy(filho.gameObject);
                else DestroyImmediate(filho.gameObject);
            }
        }

        return container;
    }

    private bool TentarEncontrarPontoNoChao(int cellX, BoundsInt bounds, out Vector3 pontoMundo)
    {
        for (int y = bounds.yMax; y >= bounds.yMin; y--)
        {
            Vector3Int celula = new Vector3Int(cellX, y, 0);
            if (!cenarioTilemap.HasTile(celula)) continue;

            Vector3 cantoInferior = cenarioTilemap.CellToWorld(celula);
            Vector3 tamanhoCelula = cenarioTilemap.layoutGrid.cellSize;
            pontoMundo = new Vector3(
                cantoInferior.x + tamanhoCelula.x * 0.5f,
                cantoInferior.y + tamanhoCelula.y,
                cantoInferior.z);
            return true;
        }
        pontoMundo = Vector3.zero;
        return false;
    }

    private void ConfigurarComoMorcegoGerado(int indice)
    {
        usarComoGerador = false;
        gerarAoIniciar = false;
        limparGeradosAoIniciar = false;
        configuradoComoGerado = true;
        morto = false;
        alturaAlinhada = true;
        ativo = true;
        xInicial = transform.position.x;
        posicaoBase = transform.position;
        direcaoAtual = indice % 2 == 0 ? -1 : 1;
        gameObject.name = "Morcego_Inimigo_" + (indice + 1).ToString("00");

        if (rb != null) rb.gravityScale = 0f;
        GarantirDetectorParede();
        AtualizarVisual();
        BuscarJogador();
    }

    private void TentarAlinharAlturaComJogador()
    {
        if (configuradoComoGerado) { alturaAlinhada = true; return; }
        if (!alinharAlturaComJogador) { alturaAlinhada = true; return; }

        float altura = TerrenoAlinhamento.ObterAlturaVoo(
            transform.position.x,
            alturaVooPadrao,
            alturaMinimaAcimaDoChao);

        transform.position = new Vector3(transform.position.x, altura, transform.position.z);
        alturaAlinhada = true;
    }

    private float ObterAlturaMinimaPermitida()
    {
        float topo = TerrenoAlinhamento.ObterTopoSuperficie(transform.position.x, transform.position.y + 10f);
        if (float.IsNegativeInfinity(topo))
            return posicaoBase.y;

        return topo + alturaMinimaAcimaDoChao;
    }

    private void LimitarAlturaMinima()
    {
        float minY = ObterAlturaMinimaPermitida();
        if (transform.position.y >= minY)
            return;

        transform.position = new Vector3(transform.position.x, minY, transform.position.z);

        if (rb != null)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(0f, rb.linearVelocity.y));
    }

    private void VerificarLimiteDaPatrulha()
    {
        float dist = transform.position.x - xInicial;
        if (direcaoAtual > 0 && dist >= distanciaPatrulhaHorizontal) Virar();
        else if (direcaoAtual < 0 && dist <= -distanciaPatrulhaHorizontal) Virar();
    }

    private void Patrulhar()
    {
        if (rb == null) return;
        rb.linearVelocity = new Vector2(direcaoAtual * velocidade, rb.linearVelocity.y);
    }

    private void VerificarParede()
    {
        if (detectorParede == null) return;
        RaycastHit2D hit = Physics2D.Raycast(
            detectorParede.position, Vector2.right * direcaoAtual,
            distanciaDeteccaoParede, camadaParedeOuTilemap);
        if (hit.collider != null) Virar();
    }

    private void Virar()
    {
        direcaoAtual *= -1;
        AtualizarVisual();
    }

    private void AtualizarVisual()
    {
        if (spriteRenderer != null)
            spriteRenderer.flipX = direcaoAtual < 0;

        if (detectorParede != null)
        {
            float x = Mathf.Abs(detectorParede.localPosition.x) * direcaoAtual;
            detectorParede.localPosition = new Vector3(x, detectorParede.localPosition.y, 0f);
        }
    }

    private void GarantirDetectorParede()
    {
        if (detectorParede != null) return;

        Transform enc = transform.Find("DetectorParede");
        if (enc != null) { detectorParede = enc; return; }

        GameObject novo = new GameObject("DetectorParede");
        novo.transform.SetParent(transform);
        novo.transform.localPosition = new Vector3(0.45f, 0f, 0f);
        detectorParede = novo.transform;
    }

    // ── Colisões ───────────────────────────────────────────────────────────

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (usarComoGerador || morto) return;

        if (collision.collider.CompareTag("Player"))
            BaterNoPlayer(collision.collider);
        else if (EstaNaLayerSelecionada(collision.collider.gameObject.layer, camadaParedeOuTilemap))
            Virar();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (usarComoGerador || morto) return;

        if (other.CompareTag("Projetil")) { Destroy(other.gameObject); ReceberAtaqueEspada(); return; }
        if (other.CompareTag("Player")) { VerificarContatoComPlayer(other); return; }
        if (EstaNaLayerSelecionada(other.gameObject.layer, camadaParedeOuTilemap)) Virar();
    }

    private void VerificarContatoComPlayer(Collider2D playerCollider)
    {
        PlayerMovement ctrl = playerCollider.GetComponent<PlayerMovement>()
                           ?? playerCollider.GetComponentInParent<PlayerMovement>();
        if (ctrl != null && ctrl.IsDashing) { ReceberAtaqueEspada(); return; }

        ShadowHunterController shadowCtrl = playerCollider.GetComponent<ShadowHunterController>()
                                        ?? playerCollider.GetComponentInParent<ShadowHunterController>();
        if (shadowCtrl != null && shadowCtrl.IsDashing) { ReceberAtaqueEspada(); return; }

        PlayerCombat combat = playerCollider.GetComponent<PlayerCombat>()
                           ?? playerCollider.GetComponentInParent<PlayerCombat>();
        if (combat != null && combat.isDashing) { ReceberAtaqueEspada(); return; }

        ShadowHunterCombat shadowCombat = playerCollider.GetComponent<ShadowHunterCombat>()
                                        ?? playerCollider.GetComponentInParent<ShadowHunterCombat>();
        if (shadowCombat != null && shadowCombat.isDashing) { ReceberAtaqueEspada(); return; }

        if (!InimigoContatoUtil.PodeCausarDanoCorpoACorpo(col, playerCollider))
            return;

        BaterNoPlayer(playerCollider);
    }

    private bool EstaNaLayerSelecionada(int layer, LayerMask layerMask)
        => ((1 << layer) & layerMask.value) != 0;

    private void BaterNoPlayer(Collider2D playerCollider)
    {
        if (Time.time < proximoDanoLiberado) return;
        proximoDanoLiberado = Time.time + cooldownDanoPlayer;

        GameManager.Instance?.RemoverPontos(pontosAoEncostarNoPlayer);

        ShadowHunterCombat shadowCombat = playerCollider.GetComponent<ShadowHunterCombat>()
                                        ?? playerCollider.GetComponentInParent<ShadowHunterCombat>();
        if (shadowCombat != null)
            shadowCombat.TakeDamage(1);
        else
        {
            PlayerCombat combat = playerCollider.GetComponent<PlayerCombat>()
                               ?? playerCollider.GetComponentInParent<PlayerCombat>();
            combat?.TakeDamage(1);
        }

        EmpurrarPlayer(playerCollider);
    }

    public void ReceberAtaqueEspada()
    {
        if (usarComoGerador || morto) return;
        GameManager.Instance?.RegistrarMorcegoDerrotado(pontosBaseAoMatar * multiplicadorPontosAoMatar, essenciaAoMatar);
        Morrer();
    }

    private void EmpurrarPlayer(Collider2D playerCollider)
    {
        if (playerCollider == null) return;

        Vector2 dir = playerCollider.transform.position - transform.position;
        if (Mathf.Abs(dir.x) < 0.01f) dir.x = -direcaoAtual;

        ShadowHunterController shadowCtrl = playerCollider.GetComponent<ShadowHunterController>()
                                        ?? playerCollider.GetComponentInParent<ShadowHunterController>();
        if (shadowCtrl != null)
        {
            shadowCtrl.ReceberEmpurrao(dir, forcaEmpurraoHorizontal, forcaEmpurraoVertical);
            return;
        }

        Movimento mov = playerCollider.GetComponent<Movimento>()
                     ?? playerCollider.GetComponentInParent<Movimento>();
        if (mov == null) return;

        mov.ReceberEmpurrao(dir, forcaEmpurraoHorizontal, forcaEmpurraoVertical);
    }

    private void Morrer()
    {
        morto = true;
        estado = Estado.Patrulha;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (col != null) col.enabled = false;
        if (spriteRenderer != null) spriteRenderer.color = Color.red;
        Destroy(gameObject, tempoParaDestruir);
    }

    private void OnDrawGizmosSelected()
    {
        if (usarComoGerador) return;
        GarantirDetectorParede();
        if (detectorParede == null) return;

        int dir = direcaoAtual == 0 ? (direcaoInicial >= 0 ? 1 : -1) : direcaoAtual;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(detectorParede.position, detectorParede.position + Vector3.right * dir * distanciaDeteccaoParede);

        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, distanciaDeteccao);
        Gizmos.color = new Color(1f, 0.6f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, distanciaLeash);
    }
}
