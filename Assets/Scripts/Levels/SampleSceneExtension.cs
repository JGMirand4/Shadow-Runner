using UnityEngine;
using UnityEngine.Tilemaps;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Estende o SampleScene com mais terreno, plataformas ajustadas e portal no fim.
/// Usa tiles de Assets/Sprites/Tiles e fundo parallax de Assets/Sprites/Background.
/// </summary>
[DefaultExecutionOrder(-40)]
public class SampleSceneExtension : MonoBehaviour
{
    private const string PastaTiles = "Assets/Sprites/Tiles/";
    private const int LayerChao = 6;
    private const int InicioExtensaoX = 61;
    private const int FimExtensaoX = 98;
    private const int YChao = -2;
    private const int YFill1 = -3;
    private const int YFill2 = -4;

    [Header("Portal")]
    [SerializeField] private bool criarPortal = true;
    [SerializeField] private string proximaCena = "Level1";
    [SerializeField] private Vector3 posicaoPortal = new Vector3(94f, 3.5f, 0f);

    [Header("Execucao")]
    [SerializeField] private bool estenderAoIniciar = true;
    [SerializeField] private bool aplicarNoEditor = true;

    [SerializeField] private TileBase tileChao;
    [SerializeField] private TileBase tileSolo;
    [SerializeField] private TileBase tilePreenchimento;
    [SerializeField] private TileBase tilePlataforma;

    private bool jaEstendido;

#if UNITY_EDITOR
    private void OnEnable()
    {
        if (Application.isPlaying || !aplicarNoEditor)
            return;

        UnityEditor.EditorApplication.delayCall += TentarBakeNoEditor;
    }

    private void OnDisable()
    {
        UnityEditor.EditorApplication.delayCall -= TentarBakeNoEditor;
    }

    private void TentarBakeNoEditor()
    {
        if (this == null || Application.isPlaying)
            return;

        BakeNoEditor();
    }
#endif

    private void Awake()
    {
        CorrigirFundosParallax();

        if (!estenderAoIniciar || jaEstendido)
            return;

        CarregarTiles();
        jaEstendido = true;
        EstenderCena();
    }

    private void CarregarTiles()
    {
        if (tileChao == null || tileSolo == null || tilePreenchimento == null || tilePlataforma == null)
            CopiarTilesDoCenarioExistente();

#if UNITY_EDITOR
        if (tileChao == null) tileChao = CarregarTile("t_ground.asset");
        if (tileSolo == null) tileSolo = CarregarTile("t_soil.asset");
        if (tilePreenchimento == null) tilePreenchimento = CarregarTile("t_fill.asset");
        if (tilePlataforma == null) tilePlataforma = CarregarTile("t_plat.asset");
#endif
    }

    private void CopiarTilesDoCenarioExistente()
    {
        Tilemap cenario = EncontrarTilemap("Cenário Tilemap") ?? EncontrarTilemap("Cenario Tilemap");
        if (cenario == null)
            return;

        if (tileChao == null)
            tileChao = cenario.GetTile(new Vector3Int(0, -2, 0));

        if (tileSolo == null)
            tileSolo = cenario.GetTile(new Vector3Int(0, -3, 0));

        if (tilePreenchimento == null)
            tilePreenchimento = cenario.GetTile(new Vector3Int(0, -4, 0));

        if (tilePlataforma == null)
            tilePlataforma = cenario.GetTile(new Vector3Int(10, 2, 0)) ?? tileChao;
    }

#if UNITY_EDITOR
    private static TileBase CarregarTile(string arquivo)
    {
        return AssetDatabase.LoadAssetAtPath<TileBase>(PastaTiles + arquivo);
    }

    [ContextMenu("Estender SampleScene agora")]
    private void EstenderNoEditor()
    {
        BakeNoEditor();
    }
#endif

    public void BakeNoEditor()
    {
        CorrigirFundosParallax();
        CarregarTiles();
        EstenderCena();
        jaEstendido = true;
        MarcarCenaSuja();
        Debug.Log("[SampleSceneExtension] Mapa estendido e portal criado.");
    }

    private void MarcarCenaSuja()
    {
#if UNITY_EDITOR
        Tilemap cenario = EncontrarTilemap("Cenário Tilemap") ?? EncontrarTilemap("Cenario Tilemap");
        if (cenario != null)
        {
            EditorUtility.SetDirty(cenario);
            EditorUtility.SetDirty(cenario.gameObject);
        }

        GameObject portal = GameObject.Find("Portal_Saida");
        if (portal != null)
            EditorUtility.SetDirty(portal);

        EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    private void CorrigirFundosParallax()
    {
        Material materialPadrao = ObterMaterialBackgroundPadrao();
        Transform background = GameObject.Find("Background")?.transform;

        if (background != null)
        {
            for (int i = background.childCount - 1; i >= 0; i--)
            {
                Transform filho = background.GetChild(i);
                if (!filho.name.StartsWith("Background_Ext_"))
                    continue;

                if (filho.name == "Background_Ext_54")
                {
                    DestruirObjeto(filho.gameObject);
                    continue;
                }

                RemoverParallaxLayer(filho.gameObject);

                SpriteRenderer sr = filho.GetComponent<SpriteRenderer>();
                if (sr != null && materialPadrao != null)
                    sr.sharedMaterial = materialPadrao;
            }
        }

        GameObject[] todos = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        foreach (GameObject go in todos)
        {
            if (go == null || !go.name.EndsWith("_tile"))
                continue;

            if (go.transform.parent == null || go.name.StartsWith("Background_Ext_"))
                DestruirObjeto(go);
        }
    }

    private static void DestruirObjeto(GameObject go)
    {
        if (go == null)
            return;

#if UNITY_EDITOR
        if (!Application.isPlaying)
            Object.DestroyImmediate(go);
        else
#endif
            Object.Destroy(go);
    }

    private void EstenderCena()
    {
        Tilemap cenario = EncontrarTilemap("Cenário Tilemap") ?? EncontrarTilemap("Cenario Tilemap");
        if (cenario == null)
        {
            Debug.LogWarning("[SampleSceneExtension] Tilemap de cenario nao encontrado.");
            return;
        }

        ReorganizarPlataformasOriginais(cenario);
        EstenderChao(cenario);
        AjustarPlataformasFinais(cenario);
        EstenderFundoParallax();
        AtualizarCollider(cenario);

        if (criarPortal)
            CriarPortal();
    }

    private void ReorganizarPlataformasOriginais(Tilemap mapa)
    {
        TileBase plat = tilePlataforma != null ? tilePlataforma : tileChao;
        if (plat == null)
            return;

        for (int x = -10; x < InicioExtensaoX; x++)
        {
            for (int y = 0; y <= 8; y++)
                mapa.SetTile(new Vector3Int(x, y, 0), null);
        }

        PreencherPlataforma(mapa, plat, 6, 0, 3);
        PreencherPlataforma(mapa, plat, 14, 1, 3);
        PreencherPlataforma(mapa, plat, 22, 1, 4);
        PreencherPlataforma(mapa, plat, 32, 2, 3);
        PreencherPlataforma(mapa, plat, 40, 1, 3);
        PreencherPlataforma(mapa, plat, 48, 2, 3);
        PreencherPlataforma(mapa, plat, 54, 1, 3);
    }

    private void EstenderChao(Tilemap mapa)
    {
        if (tileChao == null)
            return;

        for (int x = InicioExtensaoX; x <= FimExtensaoX; x++)
        {
            if (x >= 72 && x <= 75)
                continue;

            mapa.SetTile(new Vector3Int(x, YChao, 0), tileChao);

            if (tileSolo != null)
                mapa.SetTile(new Vector3Int(x, YFill1, 0), tileSolo);

            if (tilePreenchimento != null)
                mapa.SetTile(new Vector3Int(x, YFill2, 0), tilePreenchimento);
        }

        for (int x = 78; x <= 81; x++)
        {
            mapa.SetTile(new Vector3Int(x, YChao, 0), null);
            if (tilePreenchimento != null)
            {
                mapa.SetTile(new Vector3Int(x, YFill1, 0), null);
                mapa.SetTile(new Vector3Int(x, YFill2, 0), null);
            }
        }
    }

    private void AjustarPlataformasFinais(Tilemap mapa)
    {
        TileBase plat = tilePlataforma != null ? tilePlataforma : tileChao;
        if (plat == null)
            return;

        PreencherPlataforma(mapa, plat, 64, 0, 4);
        PreencherPlataforma(mapa, plat, 68, 1, 3);
        PreencherPlataforma(mapa, plat, 76, 2, 3);
        PreencherPlataforma(mapa, plat, 82, 0, 5);
        PreencherPlataforma(mapa, plat, 88, 2, 4);
        PreencherPlataforma(mapa, plat, 93, 4, 4);
    }

    private static void PreencherPlataforma(Tilemap mapa, TileBase tile, int xInicio, int y, int largura)
    {
        for (int i = 0; i < largura; i++)
            mapa.SetTile(new Vector3Int(xInicio + i, y, 0), tile);
    }

    private void EstenderFundoParallax()
    {
        Transform background = GameObject.Find("Background")?.transform;
        if (background == null)
            return;

        Sprite spriteFundo = CarregarSpriteFundo();
        if (spriteFundo == null)
            return;

        RemoverBackgroundsExtAntigos(background);

        float[] posicoesX = { 64f, 74f, 84f, 94f };
        Material materialFundo = ObterMaterialBackgroundPadrao();

        foreach (float posX in posicoesX)
        {
            string nome = $"Background_Ext_{posX:0}";
            Transform existente = background.Find(nome);
            if (existente != null)
            {
                RemoverParallaxLayer(existente.gameObject);
                continue;
            }

            GameObject go = new GameObject(nome);
            go.transform.SetParent(background);
            go.transform.position = new Vector3(posX, 0f, 4f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spriteFundo;
            sr.sortingOrder = -10;
            sr.color = new Color(0.75f, 0.72f, 0.82f, 1f);

            if (materialFundo != null)
                sr.sharedMaterial = materialFundo;
        }
    }

    private static void RemoverBackgroundsExtAntigos(Transform background)
    {
        for (int i = background.childCount - 1; i >= 0; i--)
        {
            Transform filho = background.GetChild(i);
            if (!filho.name.StartsWith("Background_Ext_"))
                continue;

            if (filho.name == "Background_Ext_54")
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    Object.DestroyImmediate(filho.gameObject);
                else
#endif
                    Object.Destroy(filho.gameObject);
            }
        }
    }

    private static Material ObterMaterialBackgroundPadrao()
    {
        SpriteRenderer referencia = GameObject.Find("Background_1")?.GetComponent<SpriteRenderer>();
        return referencia != null ? referencia.sharedMaterial : null;
    }

    private static void RemoverParallaxLayer(GameObject go)
    {
        ParallaxLayer parallax = go.GetComponent<ParallaxLayer>();
        if (parallax == null)
            return;

#if UNITY_EDITOR
        if (!Application.isPlaying)
            Object.DestroyImmediate(parallax);
        else
#endif
            Object.Destroy(parallax);

        Transform tile = go.transform.Find(go.name + "_tile");
        if (tile != null)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                Object.DestroyImmediate(tile.gameObject);
            else
#endif
                Object.Destroy(tile.gameObject);
        }
    }

    private static Sprite CarregarSpriteFundo()
    {
#if UNITY_EDITOR
        return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Background/WCP_5.png");
#else
        return null;
#endif
    }

    private void AtualizarCollider(Tilemap mapa)
    {
        TilemapCollider2D col = mapa.GetComponent<TilemapCollider2D>();
        if (col != null)
            col.ProcessTilemapChanges();
    }

    private void CriarPortal()
    {
        GameObject portal = GameObject.Find("Portal_Saida");
        if (portal == null)
            portal = CriarNovoPortal();

        ConfigurarPortalEscondido(portal);
    }

    private GameObject CriarNovoPortal()
    {
        GameObject portal = new GameObject("Portal_Saida");
        portal.transform.position = posicaoPortal;

        SpriteRenderer sr = portal.AddComponent<SpriteRenderer>();
        sr.sprite = CriarSpritePortal();
        sr.color = new Color(0.5f, 0.18f, 0.82f, 0.95f);
        sr.sortingOrder = 25;

        BoxCollider2D col = portal.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.8f, 2.6f);

        GameObject glow = new GameObject("PortalGlow");
        glow.transform.SetParent(portal.transform);
        glow.transform.localPosition = Vector3.zero;
        glow.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
        SpriteRenderer glowSr = glow.AddComponent<SpriteRenderer>();
        glowSr.sprite = sr.sprite;
        glowSr.color = new Color(0.7f, 0.3f, 1f, 0.3f);
        glowSr.sortingOrder = 24;

        return portal;
    }

    private void ConfigurarPortalEscondido(GameObject portal)
    {
        GarantirSpritePortal(portal);
        portal.SetActive(false);

        MorcegoSpawner spawner = FindFirstObjectByType<MorcegoSpawner>();
        StageObjectiveManager objetivo = FindFirstObjectByType<StageObjectiveManager>();
        if (objetivo == null)
            objetivo = new GameObject("StageObjective").AddComponent<StageObjectiveManager>();

        objetivo.ConfigurarPortal(spawner, portal);

        StageExitTrigger exit = portal.GetComponent<StageExitTrigger>();
        if (exit == null)
            exit = portal.AddComponent<StageExitTrigger>();

        exit.Configurar(proximaCena, exigirObjetivo: true, objetivo);
    }

    private static void GarantirSpritePortal(GameObject portal)
    {
        Sprite sprite = CriarSpritePortal();
        SpriteRenderer sr = portal.GetComponent<SpriteRenderer>();
        if (sr != null)
            sr.sprite = sprite;

        Transform glow = portal.transform.Find("PortalGlow");
        if (glow != null)
        {
            SpriteRenderer glowSr = glow.GetComponent<SpriteRenderer>();
            if (glowSr != null)
                glowSr.sprite = sprite;
        }
    }

    private static Sprite CriarSpritePortal()
    {
        Texture2D tex = new Texture2D(16, 24);
        for (int y = 0; y < 24; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool oval = ((x - 8f) * (x - 8f)) / 49f + ((y - 12f) * (y - 12f)) / 100f <= 1f;
                tex.SetPixel(x, y, oval ? Color.white : new Color(1f, 1f, 1f, 0.2f));
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 24), new Vector2(0.5f, 0.5f), 16f);
    }

    private static Tilemap EncontrarTilemap(string nome)
    {
        GameObject go = GameObject.Find(nome);
        return go != null ? go.GetComponent<Tilemap>() : null;
    }
}
