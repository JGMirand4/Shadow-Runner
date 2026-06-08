#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class ShadeflitAssetUtility
{
    public const string CaminhoPrefab = "Assets/Prefabs/Shadeflit.prefab";
    private const string PastaShadeflit = "Assets/SHADOW Series - The Free Assets/SHADOW Series - Shadeflit (Free)/";

    public static GameObject CarregarPrefab()
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(CaminhoPrefab);
    }

    public static void GarantirPrefab()
    {
        if (CarregarPrefab() != null)
            return;

        CriarPrefab();
    }

    public static void CriarPrefab()
    {
        GameObject raiz = new GameObject("Shadeflit");
        raiz.tag = "Inimigo";
        raiz.layer = 7;
        raiz.transform.localScale = Vector3.one * 4f;

        SpriteRenderer sr = raiz.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 8;

        Rigidbody2D rb = raiz.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 2.5f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D colPes = raiz.AddComponent<BoxCollider2D>();
        colPes.size = new Vector2(0.42f, 0.1f);
        colPes.offset = new Vector2(0.22f, 0.05f);

        GameObject hurtbox = new GameObject("Hurtbox");
        hurtbox.transform.SetParent(raiz.transform);
        hurtbox.transform.localPosition = Vector3.zero;
        hurtbox.transform.localScale = Vector3.one;
        hurtbox.layer = 7;
        hurtbox.tag = "Inimigo";

        BoxCollider2D colHurtbox = hurtbox.AddComponent<BoxCollider2D>();
        colHurtbox.isTrigger = true;
        colHurtbox.size = new Vector2(0.72f, 0.95f);
        colHurtbox.offset = new Vector2(0.28f, 0.48f);

        ShadowHunterSpriteAnimator animator = raiz.AddComponent<ShadowHunterSpriteAnimator>();
        raiz.AddComponent<ShadeflitController>();

        List<ShadowHunterSpriteClip> clips = new List<ShadowHunterSpriteClip>
        {
            CriarClip("idle", PastaShadeflit + "idle.png", true),
            CriarClip("run", PastaShadeflit + "run.png", true),
            CriarClip("run-turn", PastaShadeflit + "run-turn.png", false)
        };

        SerializedObject so = new SerializedObject(animator);
        SerializedProperty clipsProp = so.FindProperty("clips");
        clipsProp.ClearArray();

        for (int i = 0; i < clips.Count; i++)
        {
            clipsProp.InsertArrayElementAtIndex(i);
            SerializedProperty elem = clipsProp.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("nome").stringValue = clips[i].nome;
            elem.FindPropertyRelative("fps").floatValue = 10f;
            elem.FindPropertyRelative("loop").boolValue = clips[i].loop;

            SerializedProperty frames = elem.FindPropertyRelative("frames");
            frames.ClearArray();
            for (int f = 0; f < clips[i].frames.Length; f++)
            {
                frames.InsertArrayElementAtIndex(f);
                frames.GetArrayElementAtIndex(f).objectReferenceValue = clips[i].frames[f];
            }
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        animator.ReconstruirCache();

        if (clips[0].frames.Length > 0)
            sr.sprite = clips[0].frames[0];

        GameObject existente = CarregarPrefab();
        if (existente == null)
            PrefabUtility.SaveAsPrefabAsset(raiz, CaminhoPrefab);
        else
            PrefabUtility.SaveAsPrefabAssetAndConnect(raiz, CaminhoPrefab, InteractionMode.AutomatedAction);

        Object.DestroyImmediate(raiz);
    }

    private static ShadowHunterSpriteClip CriarClip(string nome, string caminhoPng, bool loop)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(caminhoPng);
        List<Sprite> frames = new List<Sprite>();

        foreach (Object asset in assets)
        {
            if (asset is Sprite sprite)
                frames.Add(sprite);
        }

        frames.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        return new ShadowHunterSpriteClip
        {
            nome = nome,
            frames = frames.ToArray(),
            fps = 10f,
            loop = loop
        };
    }
}
#endif
