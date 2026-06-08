using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ShadowHunterSpriteClip
{
    public string nome;
    public Sprite[] frames;
    public float fps = 10f;
    public bool loop;
}

public class ShadowHunterSpriteAnimator : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float fpsPadrao = 10f;
    [SerializeField] private List<ShadowHunterSpriteClip> clips = new List<ShadowHunterSpriteClip>();

    private readonly Dictionary<string, ShadowHunterSpriteClip> cache = new Dictionary<string, ShadowHunterSpriteClip>(StringComparer.OrdinalIgnoreCase);

    private ShadowHunterSpriteClip clipAtual;
    private int frameAtual = -1;
    private float tempoClip;
    private bool tocandoAcao;
    private bool loopAtual;

    public bool EstaTocandoAcao => tocandoAcao;
    public bool PermitirRetornoIdle { get; set; } = true;
    public string ClipAtual => clipAtual != null ? clipAtual.nome : string.Empty;

    public event Action<string> AoTerminarClip;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        ReconstruirCache();
    }

    public void ReconstruirCache()
    {
        cache.Clear();

        foreach (ShadowHunterSpriteClip clip in clips)
        {
            if (clip == null || string.IsNullOrWhiteSpace(clip.nome) || clip.frames == null || clip.frames.Length == 0)
                continue;

            string chave = NormalizarNome(clip.nome);
            clip.nome = chave;
            cache[chave] = clip;
        }
    }

    public static string NormalizarNome(string nome)
    {
        return string.IsNullOrWhiteSpace(nome) ? string.Empty : nome.Trim();
    }

    public bool TemClip(string nome)
    {
        return TryObterClip(nome, out _);
    }

    public float CalcularDuracao(string nome)
    {
        if (!TryObterClip(nome, out ShadowHunterSpriteClip clip))
            return 0f;

        float fps = ObterFps(clip);
        return clip.frames.Length / fps;
    }

    public IReadOnlyList<string> ListarNomes()
    {
        List<string> nomes = new List<string>(cache.Count);

        foreach (KeyValuePair<string, ShadowHunterSpriteClip> par in cache)
            nomes.Add(par.Key);

        nomes.Sort(StringComparer.OrdinalIgnoreCase);
        return nomes;
    }

    public bool TocarLoop(string nome)
    {
        if (!TryObterClip(nome, out ShadowHunterSpriteClip clip))
            return false;

        if (clipAtual == clip && loopAtual && tocandoAcao == false)
            return true;

        clipAtual = clip;
        loopAtual = true;
        tocandoAcao = false;
        ReiniciarClip();
        return true;
    }

    public bool TocarUmaVez(string nome)
    {
        if (!TryObterClip(nome, out ShadowHunterSpriteClip clip))
            return false;

        clipAtual = clip;
        loopAtual = false;
        tocandoAcao = true;
        ReiniciarClip();
        return true;
    }

    public void DefinirClips(List<ShadowHunterSpriteClip> novosClips)
    {
        clips = novosClips ?? new List<ShadowHunterSpriteClip>();
        ReconstruirCache();
    }

    private void Start()
    {
        if (clipAtual == null && cache.Count > 0)
            TocarLoop("idle");
    }

    private void Update()
    {
        AtualizarFrame();
    }

    private void ReiniciarClip()
    {
        tempoClip = 0f;
        frameAtual = -1;
        AplicarFrame(0);
    }

    private void AtualizarFrame()
    {
        if (clipAtual == null || clipAtual.frames == null || clipAtual.frames.Length == 0 || spriteRenderer == null)
            return;

        float fps = ObterFps(clipAtual);
        tempoClip += Time.deltaTime;
        int proximoFrame = Mathf.FloorToInt(tempoClip * fps);

        if (loopAtual)
        {
            proximoFrame %= clipAtual.frames.Length;
            AplicarFrame(proximoFrame);
            return;
        }

        if (proximoFrame >= clipAtual.frames.Length)
        {
            int ultimoFrame = clipAtual.frames.Length - 1;
            AplicarFrame(ultimoFrame);

            string nomeFinalizado = clipAtual.nome;
            tocandoAcao = false;
            AoTerminarClip?.Invoke(nomeFinalizado);

            if (PermitirRetornoIdle && TemClip("idle"))
                TocarLoop("idle");

            return;
        }

        AplicarFrame(proximoFrame);
    }

    private float ObterFps(ShadowHunterSpriteClip clip)
    {
        return clip.fps > 0f ? clip.fps : fpsPadrao;
    }

    private bool TryObterClip(string nome, out ShadowHunterSpriteClip clip)
    {
        clip = null;
        string chave = NormalizarNome(nome);

        if (string.IsNullOrEmpty(chave))
            return false;

        if (cache.TryGetValue(chave, out clip))
            return true;

        foreach (KeyValuePair<string, ShadowHunterSpriteClip> par in cache)
        {
            if (string.Equals(par.Key, chave, StringComparison.OrdinalIgnoreCase))
            {
                clip = par.Value;
                return true;
            }
        }

        return false;
    }

    private void AplicarFrame(int indice)
    {
        if (frameAtual == indice || clipAtual.frames == null || indice < 0 || indice >= clipAtual.frames.Length)
            return;

        frameAtual = indice;
        spriteRenderer.sprite = clipAtual.frames[indice];
    }
}
