using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HealthBar : MonoBehaviour
{
    private RectTransform hpFillRect;
    private RectTransform dashFillRect;
    private TMP_Text hpCountText;
    private TMP_Text pontosText;
    private TMP_Text essenciaText;
    private TMP_Text ondaText;
    private TMP_Text dashLabelText;

    private static readonly Color PanelColor     = new Color(0.06f, 0.05f, 0.10f, 0.92f);
    private static readonly Color BorderColor    = new Color(0.55f, 0.28f, 0.82f, 0.85f);
    private static readonly Color AccentColor    = new Color(0.72f, 0.45f, 1.00f, 1f);
    private static readonly Color HpBgColor      = new Color(0.14f, 0.05f, 0.08f, 1f);
    private static readonly Color HpFillColor    = new Color(0.92f, 0.18f, 0.28f, 1f);
    private static readonly Color DashBgColor    = new Color(0.10f, 0.12f, 0.20f, 1f);
    private static readonly Color DashFillReady  = new Color(0.35f, 0.85f, 1.00f, 1f);
    private static readonly Color DashFillCharge = new Color(0.25f, 0.55f, 0.95f, 1f);
    private static readonly Color StatLabelColor = new Color(0.75f, 0.70f, 0.88f, 1f);
    private static readonly Color StatValueColor = new Color(0.95f, 0.93f, 1.00f, 1f);

    private GameObject root;
    private Image dashFillImage;
    private PlayerCombat playerCombat;
    private ShadowHunterCombat shadowCombat;
    private ShadowHunterController shadowController;
    private int lastHealth = -1;
    private int lastPontos = -1;
    private int lastEssencia = -1;
    private int lastOnda = -1;

    private void Awake() => BuildUI();

    private void Update()
    {
        if (GameManager.Instance?.JogadorAtual != null)
        {
            if (shadowCombat == null)
                shadowCombat = GameManager.Instance.JogadorAtual.GetComponent<ShadowHunterCombat>();

            if (playerCombat == null)
                playerCombat = GameManager.Instance.JogadorAtual.GetComponent<PlayerCombat>();

            if (shadowController == null)
                shadowController = GameManager.Instance.JogadorAtual.GetComponent<ShadowHunterController>();
        }

        int vidaAtual = -1;
        int vidaMaxima = 0;

        if (shadowCombat != null)
        {
            vidaAtual = shadowCombat.CurrentHealth;
            vidaMaxima = shadowCombat.MaxHealth;
        }
        else if (playerCombat != null)
        {
            vidaAtual = playerCombat.CurrentHealth;
            vidaMaxima = playerCombat.MaxHealth;
        }

        if (vidaAtual >= 0 && vidaAtual != lastHealth)
        {
            lastHealth = vidaAtual;
            UpdateHealth(vidaAtual, vidaMaxima);
        }

        AtualizarStats();
        AtualizarDash();

        if (root == null)
            return;

        bool menuAberto = MenuController.Instance != null &&
                          (!MenuController.Instance.JogoIniciado ||
                           MenuController.Instance.JogoPausado  ||
                           MenuController.Instance.JogoTerminou);
        root.SetActive(!menuAberto);
    }

    public void UpdateHealth(int current, int max)
    {
        if (hpFillRect == null || max <= 0)
            return;

        hpFillRect.anchorMax = new Vector2((float)current / max, 1f);

        if (hpCountText != null)
            hpCountText.text = $"{current}/{max}";
    }

    private void AtualizarStats()
    {
        if (GameManager.Instance == null)
            return;

        if (pontosText != null && GameManager.Instance.Pontuacao != lastPontos)
        {
            lastPontos = GameManager.Instance.Pontuacao;
            pontosText.text = lastPontos.ToString("N0");
        }

        if (essenciaText != null && GameManager.Instance.Essencia != lastEssencia)
        {
            lastEssencia = GameManager.Instance.Essencia;
            essenciaText.text = lastEssencia.ToString();
        }

        if (ondaText != null && GameManager.Instance.OndaAtual != lastOnda)
        {
            lastOnda = GameManager.Instance.OndaAtual;
            ondaText.text = lastOnda.ToString();
        }
    }

    private void AtualizarDash()
    {
        if (dashFillRect == null || dashFillImage == null)
            return;

        float progresso = shadowController != null ? shadowController.DashRecargaProgresso : 1f;
        dashFillRect.anchorMax = new Vector2(progresso, 1f);

        bool pronto = shadowController == null || shadowController.DashPronto;
        dashFillImage.color = pronto ? DashFillReady : DashFillCharge;

        if (dashLabelText != null)
            dashLabelText.text = pronto ? "SHIFT" : "···";
    }

    private void BuildUI()
    {
        GameObject canvasGO = new GameObject("[HUD] PlayerHud");
        DontDestroyOnLoad(canvasGO);

        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        var outer = MakeRect(canvasGO.transform, "HudPanelOuter");
        root = outer.gameObject;
        SetAnchors(outer, Vector2.zero, Vector2.zero, Vector2.zero,
            new Vector2(300, 148), new Vector2(18, 18));
        MakeImage(outer, BorderColor);

        var inner = MakeRect(outer, "HudPanelInner");
        inner.anchorMin = Vector2.zero;
        inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(3, 3);
        inner.offsetMax = new Vector2(-3, -3);
        MakeImage(inner, PanelColor);

        CriarLinhaHp(inner);
        CriarLinhaStats(inner);
        CriarLinhaDash(inner);
    }

    private void CriarLinhaHp(RectTransform painel)
    {
        var row = MakeRect(painel, "HpRow");
        row.anchorMin = new Vector2(0, 1);
        row.anchorMax = new Vector2(1, 1);
        row.pivot = new Vector2(0.5f, 1f);
        row.sizeDelta = new Vector2(-20, 36);
        row.anchoredPosition = new Vector2(0, -10);

        var label = MakeRect(row, "HpLabel");
        label.anchorMin = new Vector2(0, 0);
        label.anchorMax = new Vector2(0, 1);
        label.pivot = new Vector2(0, 0.5f);
        label.sizeDelta = new Vector2(34, 0);
        label.anchoredPosition = Vector2.zero;
        var labelText = label.gameObject.AddComponent<TextMeshProUGUI>();
        ConfigurarTexto(labelText, "HP", 15f, AccentColor, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);

        var barBg = MakeRect(row, "HpBarBg");
        barBg.anchorMin = new Vector2(0, 0);
        barBg.anchorMax = new Vector2(1, 1);
        barBg.offsetMin = new Vector2(38, 4);
        barBg.offsetMax = new Vector2(-4, -4);
        MakeImage(barBg, HpBgColor);

        var fill = MakeRect(barBg, "HpFill");
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        MakeImage(fill, HpFillColor);
        hpFillRect = fill;

        var count = MakeRect(barBg, "HpCount");
        count.anchorMin = Vector2.zero;
        count.anchorMax = Vector2.one;
        count.offsetMin = Vector2.zero;
        count.offsetMax = Vector2.zero;
        hpCountText = count.gameObject.AddComponent<TextMeshProUGUI>();
        ConfigurarTexto(hpCountText, "5/5", 14f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
    }

    private void CriarLinhaStats(RectTransform painel)
    {
        var row = MakeRect(painel, "StatsRow");
        row.anchorMin = new Vector2(0, 1);
        row.anchorMax = new Vector2(1, 1);
        row.pivot = new Vector2(0.5f, 1f);
        row.sizeDelta = new Vector2(-20, 44);
        row.anchoredPosition = new Vector2(0, -52);

        CriarStatCelula(row, "Pontos", "0", 0f, out pontosText);
        CriarStatCelula(row, "Essência", "0", 0.34f, out essenciaText);
        CriarStatCelula(row, "Onda", "1", 0.68f, out ondaText);
    }

    private void CriarStatCelula(RectTransform row, string titulo, string valorInicial, float anchorX,
        out TMP_Text valorText)
    {
        var cell = MakeRect(row, titulo + "Cell");
        cell.anchorMin = new Vector2(anchorX, 0);
        cell.anchorMax = new Vector2(anchorX + 0.32f, 1);
        cell.offsetMin = new Vector2(2, 0);
        cell.offsetMax = new Vector2(-2, 0);

        var tituloRect = MakeRect(cell, titulo + "Label");
        tituloRect.anchorMin = new Vector2(0, 0.55f);
        tituloRect.anchorMax = new Vector2(1, 1);
        tituloRect.offsetMin = Vector2.zero;
        tituloRect.offsetMax = Vector2.zero;
        var tituloText = tituloRect.gameObject.AddComponent<TextMeshProUGUI>();
        ConfigurarTexto(tituloText, titulo.ToUpper(), 11f, StatLabelColor, FontStyles.Bold, TextAlignmentOptions.BottomLeft);

        var valorRect = MakeRect(cell, titulo + "Value");
        valorRect.anchorMin = new Vector2(0, 0);
        valorRect.anchorMax = new Vector2(1, 0.55f);
        valorRect.offsetMin = Vector2.zero;
        valorRect.offsetMax = Vector2.zero;
        valorText = valorRect.gameObject.AddComponent<TextMeshProUGUI>();
        ConfigurarTexto(valorText, valorInicial, 18f, StatValueColor, FontStyles.Bold, TextAlignmentOptions.TopLeft);
    }

    private void CriarLinhaDash(RectTransform painel)
    {
        var row = MakeRect(painel, "DashRow");
        row.anchorMin = new Vector2(0, 0);
        row.anchorMax = new Vector2(1, 0);
        row.pivot = new Vector2(0.5f, 0f);
        row.sizeDelta = new Vector2(-20, 36);
        row.anchoredPosition = new Vector2(0, 12);

        var iconBg = MakeRect(row, "DashIconBg");
        iconBg.anchorMin = new Vector2(0, 0);
        iconBg.anchorMax = new Vector2(0, 1);
        iconBg.pivot = new Vector2(0, 0.5f);
        iconBg.sizeDelta = new Vector2(34, 0);
        iconBg.anchoredPosition = Vector2.zero;
        MakeImage(iconBg, new Color(0.12f, 0.16f, 0.28f, 1f));

        var icon = MakeRect(iconBg, "DashIcon");
        icon.anchorMin = Vector2.zero;
        icon.anchorMax = Vector2.one;
        icon.offsetMin = Vector2.zero;
        icon.offsetMax = Vector2.zero;
        dashLabelText = icon.gameObject.AddComponent<TextMeshProUGUI>();
        ConfigurarTexto(dashLabelText, "SHIFT", 10f, DashFillReady, FontStyles.Bold, TextAlignmentOptions.Center);

        var barBg = MakeRect(row, "DashBarBg");
        barBg.anchorMin = new Vector2(0, 0);
        barBg.anchorMax = new Vector2(1, 1);
        barBg.offsetMin = new Vector2(38, 4);
        barBg.offsetMax = new Vector2(-4, -4);
        MakeImage(barBg, DashBgColor);

        var fill = MakeRect(barBg, "DashFill");
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        dashFillImage = MakeImage(fill, DashFillCharge);
        dashFillRect = fill;

        var hint = MakeRect(barBg, "DashHint");
        hint.anchorMin = Vector2.zero;
        hint.anchorMax = Vector2.one;
        hint.offsetMin = Vector2.zero;
        hint.offsetMax = Vector2.zero;
        var hintText = hint.gameObject.AddComponent<TextMeshProUGUI>();
        ConfigurarTexto(hintText, "DASH", 11f, new Color(1f, 1f, 1f, 0.45f), FontStyles.Bold, TextAlignmentOptions.Center);
    }

    private static void ConfigurarTexto(TMP_Text texto, string conteudo, float tamanho, Color cor,
        FontStyles estilo, TextAlignmentOptions alinhamento)
    {
        texto.text = conteudo;
        texto.fontSize = tamanho;
        texto.fontStyle = estilo;
        texto.color = cor;
        texto.alignment = alinhamento;
        texto.enableWordWrapping = false;
        texto.raycastTarget = false;
        texto.outlineWidth = 0.25f;
        texto.outlineColor = new Color32(0, 0, 0, 180);
    }

    private static RectTransform MakeRect(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<RectTransform>();
    }

    private static RectTransform MakeRect(RectTransform parent, string name)
        => MakeRect(parent.transform, name);

    private static void SetAnchors(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 sizeDelta, Vector2 anchoredPos)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.sizeDelta = sizeDelta;
        rt.anchoredPosition = anchoredPos;
    }

    private static Image MakeImage(RectTransform rt, Color color)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }
}
