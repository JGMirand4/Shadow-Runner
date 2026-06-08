#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class ShadowHunterAsepritePopulator
{
    private const string CaminhoAsepritePadrao = "Assets/SHADOW Series - The Blind Huntress/SHADOW Series - The Blind Huntress.aseprite";

    [MenuItem("Shadow Hunter/Popular animacoes do Aseprite (selecionado)")]
    private static void PopularSelecionado()
    {
        if (Selection.activeGameObject == null)
        {
            EditorUtility.DisplayDialog("Shadow Hunter", "Selecione o GameObject com ShadowHunterSpriteAnimator.", "OK");
            return;
        }

        ShadowHunterSpriteAnimator animator = Selection.activeGameObject.GetComponent<ShadowHunterSpriteAnimator>();
        if (animator == null)
        {
            EditorUtility.DisplayDialog("Shadow Hunter", "O objeto selecionado nao possui ShadowHunterSpriteAnimator.", "OK");
            return;
        }

        PopularAnimator(animator, CaminhoAsepritePadrao);
    }

    [MenuItem("Shadow Hunter/Criar prefab ShadowHunter")]
    private static void CriarPrefab()
    {
        GameObject root = new GameObject("ShadowHunter");
        root.tag = "Player";

        SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 10;

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        BoxCollider2D col = root.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.15f, 0.39f);
        col.offset = new Vector2(-0.015f, 0.675f);

        root.AddComponent<ShadowHunterSpriteAnimator>();
        root.AddComponent<ShadowHunterCombat>();
        root.AddComponent<ShadowHunterController>();
        root.AddComponent<PlayerLimboKill>();

        GameObject ground = new GameObject("GroundCheck");
        ground.transform.SetParent(root.transform);
        ground.transform.localPosition = new Vector3(0f, 0f, 0f);

        GameObject attack = new GameObject("AttackPoint");
        attack.transform.SetParent(root.transform);
        attack.transform.localPosition = new Vector3(0.45f, 0.2f, 0f);

        root.transform.localScale = new Vector3(4f, 4f, 1f);

        ShadowHunterSpriteAnimator anim = root.GetComponent<ShadowHunterSpriteAnimator>();
        PopularAnimator(anim, CaminhoAsepritePadrao);

        ShadowHunterController ctrl = root.GetComponent<ShadowHunterController>();
        SerializedObject soCtrl = new SerializedObject(ctrl);
        soCtrl.FindProperty("groundCheck").objectReferenceValue = ground.transform;
        soCtrl.ApplyModifiedPropertiesWithoutUndo();

        string pasta = "Assets/Prefabs";
        if (!AssetDatabase.IsValidFolder(pasta))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        string caminhoPrefab = pasta + "/ShadowHunter.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, caminhoPrefab);
        Object.DestroyImmediate(root);

        EditorUtility.DisplayDialog("Shadow Hunter", "Prefab criado em Assets/Prefabs/ShadowHunter.prefab", "OK");
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(caminhoPrefab);
    }

    public static void PopularAnimator(ShadowHunterSpriteAnimator animator, string caminhoAseprite)
    {
        List<ShadowHunterSpriteClip> clips = ExtrairClips(caminhoAseprite);
        animator.DefinirClips(clips);

        EditorUtility.SetDirty(animator);
        Debug.Log($"[Shadow Hunter] {clips.Count} animacoes carregadas de {caminhoAseprite}");

        foreach (ShadowHunterSpriteClip clip in clips)
            Debug.Log($"  - {clip.nome} ({clip.frames.Length} frames, loop={clip.loop})");
    }

    public static List<ShadowHunterSpriteClip> ExtrairClips(string caminhoAseprite)
    {
        List<ShadowHunterSpriteClip> resultado = new List<ShadowHunterSpriteClip>();
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(caminhoAseprite);

        if (assets == null || assets.Length == 0)
        {
            Debug.LogError($"[Shadow Hunter] Nao foi possivel ler: {caminhoAseprite}");
            return resultado;
        }

        foreach (Object asset in assets)
        {
            AnimationClip clip = asset as AnimationClip;
            if (clip == null || clip.name.StartsWith("__"))
                continue;

            Sprite[] frames = ExtrairSpritesDoClip(clip);
            if (frames.Length == 0)
                continue;

            resultado.Add(new ShadowHunterSpriteClip
            {
                nome = ShadowHunterSpriteAnimator.NormalizarNome(clip.name),
                frames = frames,
                fps = ConverterFpsAseprite(clip.frameRate),
                loop = clip.isLooping
            });
        }

        if (resultado.Count == 0)
            resultado.AddRange(CriarClipsPorFrames(caminhoAseprite));

        resultado.Sort((a, b) => string.Compare(a.nome, b.nome, System.StringComparison.OrdinalIgnoreCase));
        return resultado;
    }

    private static List<ShadowHunterSpriteClip> CriarClipsPorFrames(string caminhoAseprite)
    {
        List<ShadowHunterSpriteClip> clips = new List<ShadowHunterSpriteClip>();
        Dictionary<int, Sprite> frames = CarregarSpritesNumerados(caminhoAseprite);

        if (frames.Count == 0)
            return clips;

        (string nome, int inicio, int fim, bool loop)[] mapa =
        {
            ("idle", 0, 7, true),
            ("run", 8, 15, true),
            ("jump", 16, 23, false),
            ("fall", 24, 31, true),
            ("Dash", 32, 39, false),
            ("down-attack", 40, 47, false),
            ("mid-air", 48, 55, true),
            ("attack", 56, 63, false),
            ("attack_0", 80, 82, false),
            ("attack_1", 83, 85, false),
            ("attack_2", 96, 98, false),
            ("attack_3", 100, 103, false),
            ("dash", 108, 115, false),
            ("up-attack", 116, 117, false),
            ("idle-up-attack", 118, 121, false),
            ("hit", 122, 122, false),
            ("death", 123, 128, false)
        };

        foreach ((string nome, int inicio, int fim, bool loop) entrada in mapa)
        {
            List<Sprite> sprites = new List<Sprite>();

            for (int i = entrada.inicio; i <= entrada.fim; i++)
            {
                if (frames.TryGetValue(i, out Sprite sprite) && sprite != null)
                    sprites.Add(sprite);
            }

            if (sprites.Count == 0)
                continue;

            clips.Add(new ShadowHunterSpriteClip
            {
                nome = entrada.nome,
                frames = sprites.ToArray(),
                fps = 10f,
                loop = entrada.loop
            });
        }

        return clips;
    }

    private static Dictionary<int, Sprite> CarregarSpritesNumerados(string caminhoAseprite)
    {
        Dictionary<int, Sprite> frames = new Dictionary<int, Sprite>();
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(caminhoAseprite);

        foreach (Object asset in assets)
        {
            Sprite sprite = asset as Sprite;
            if (sprite == null || !sprite.name.StartsWith("Frame_"))
                continue;

            if (int.TryParse(sprite.name.Substring(6), out int indice))
                frames[indice] = sprite;
        }

        return frames;
    }

    private static Sprite[] ExtrairSpritesDoClip(AnimationClip clip)
    {
        EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);

        foreach (EditorCurveBinding binding in bindings)
        {
            if (binding.propertyName != "m_Sprite")
                continue;

            ObjectReferenceKeyframe[] keyframes = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            Sprite[] sprites = new Sprite[keyframes.Length];

            for (int i = 0; i < keyframes.Length; i++)
                sprites[i] = keyframes[i].value as Sprite;

            return sprites;
        }

        return new Sprite[0];
    }

    private static float ConverterFpsAseprite(float frameRate)
    {
        if (frameRate <= 0f)
            return 10f;

        // O importador Aseprite costuma gravar 100 (= 100ms/frame = 10 FPS reais).
        if (frameRate >= 50f)
            return frameRate / 10f;

        return frameRate;
    }
}
#endif
