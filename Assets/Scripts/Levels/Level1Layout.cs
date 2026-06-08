using UnityEngine;
using UnityEngine.Tilemaps;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Arena fechada para boss fight (Level1). O boss sera adicionado depois.
/// Usa tiles de Assets/Sprites/Tiles.
/// </summary>
[DefaultExecutionOrder(-50)]
public class Level1Layout : MonoBehaviour
{
    private const string PastaTiles = "Assets/Sprites/Tiles/";
    private const int LayerChao = 6;

    [Header("Configuracao")]
    [SerializeField] private bool construirAoIniciar = true;
    [SerializeField] private bool aplicarNoEditor = true;
    [SerializeField] private Vector3 spawnPosition = new Vector3(-12f, 0.5f, 0f);
    [SerializeField] private Vector3 bossSpawnPosition = new Vector3(10f, 0.5f, 0f);

    [Header("Tiles (auto no Editor)")]
    [SerializeField] private TileBase tileChao;
    [SerializeField] private TileBase tileSolo;
    [SerializeField] private TileBase tilePreenchimento;
    [SerializeField] private TileBase tilePlataforma;

    private bool jaConstruido;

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
        GarantirTilesCarregados();

        if (!construirAoIniciar || jaConstruido)
            return;

        jaConstruido = true;
        ConstruirArena();
    }

    private void GarantirTilesCarregados()
    {
#if UNITY_EDITOR
        if (tileChao == null) tileChao = CarregarTile("t_ground.asset");
        if (tileSolo == null) tileSolo = CarregarTile("t_soil.asset");
        if (tilePreenchimento == null) tilePreenchimento = CarregarTile("t_fill.asset");
        if (tilePlataforma == null) tilePlataforma = CarregarTile("t_plat.asset");
#endif
    }

#if UNITY_EDITOR
    private static TileBase CarregarTile(string nomeArquivo)
    {
        return AssetDatabase.LoadAssetAtPath<TileBase>(PastaTiles + nomeArquivo);
    }

    [ContextMenu("Reconstruir Arena Boss")]
    private void ReconstruirNoEditor()
    {
        BakeNoEditor();
    }

    public void BakeNoEditor()
    {
        jaConstruido = false;
        LimparFilhos();
        GarantirTilesCarregados();
        ConstruirArena();
        jaConstruido = true;
        MarcarCenaSuja();
    }

    private void MarcarCenaSuja()
    {
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    private void LimparFilhos()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
    }
#endif

    private void ConstruirArena()
    {
        AplicarAtmosfera();

        Grid grid = CriarGrid();
        Tilemap fundo = CriarTilemap("Background Tilemap", grid, sortingOrder: -10, layer: 0);
        Tilemap cenario = CriarTilemap("Cenario Tilemap", grid, sortingOrder: 0, layer: LayerChao);
        Tilemap decoracao = CriarTilemap("Decoracao Tilemap", grid, sortingOrder: 5, layer: 0);

        PreencherFundo(fundo);
        PreencherChaoArena(cenario);
        PreencherParedes(cenario);
        PreencherPlataformasLaterais(cenario);
        PreencherDecoracao(decoracao);
        CriarSpawn();
        CriarBossSpawnMarcador();
        CriarLimitesArena();
    }

    private void AplicarAtmosfera()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.backgroundColor = new Color(0.04f, 0.03f, 0.08f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.045f;
        RenderSettings.fogColor = new Color(0.06f, 0.04f, 0.1f, 1f);
        RenderSettings.ambientLight = new Color(0.18f, 0.15f, 0.22f, 1f);
    }

    private Grid CriarGrid()
    {
        GameObject go = new GameObject("Grid");
        go.transform.SetParent(transform);
        Grid grid = go.AddComponent<Grid>();
        grid.cellSize = Vector3.one;
        return grid;
    }

    private Tilemap CriarTilemap(string nome, Grid grid, int sortingOrder, int layer)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(grid.transform);
        go.layer = layer;

        Tilemap tilemap = go.AddComponent<Tilemap>();
        TilemapRenderer renderer = go.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = sortingOrder;

        if (layer == LayerChao)
        {
            go.AddComponent<TilemapCollider2D>();
            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
        }

        return tilemap;
    }

    private void PreencherFundo(Tilemap mapa)
    {
        Sprite spriteFundo = CarregarSpriteFundo();
        if (spriteFundo == null)
            return;

        Transform container = new GameObject("ParallaxFundo").transform;
        container.SetParent(transform);

        float[] posicoes = { -8f, 0f, 8f, 16f };
        foreach (float posX in posicoes)
        {
            GameObject bg = new GameObject($"BG_{posX:0}");
            bg.transform.SetParent(container);
            bg.transform.position = new Vector3(posX, 1f, 5f);

            SpriteRenderer sr = bg.AddComponent<SpriteRenderer>();
            sr.sprite = spriteFundo;
            sr.sortingOrder = -12;
            sr.color = new Color(0.45f, 0.38f, 0.55f, 1f);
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

    private void PreencherChaoArena(Tilemap mapa)
    {
        if (tileChao == null)
            return;

        for (int x = -16; x <= 16; x++)
        {
            mapa.SetTile(new Vector3Int(x, -2, 0), tileChao);

            if (tileSolo != null)
                mapa.SetTile(new Vector3Int(x, -3, 0), tileSolo);

            if (tilePreenchimento != null)
            {
                for (int y = -7; y < -3; y++)
                    mapa.SetTile(new Vector3Int(x, y, 0), tilePreenchimento);
            }
        }
    }

    private void PreencherParedes(Tilemap mapa)
    {
        TileBase parede = tilePlataforma != null ? tilePlataforma : tileChao;
        if (parede == null)
            return;

        for (int y = -1; y <= 9; y++)
        {
            mapa.SetTile(new Vector3Int(-17, y, 0), parede);
            mapa.SetTile(new Vector3Int(17, y, 0), parede);
        }

        for (int x = -16; x <= 16; x++)
            mapa.SetTile(new Vector3Int(x, 10, 0), parede);
    }

    private void PreencherPlataformasLaterais(Tilemap mapa)
    {
        TileBase plat = tilePlataforma != null ? tilePlataforma : tileChao;
        if (plat == null)
            return;

        PreencherLinha(mapa, plat, -9, 0, 4);
        PreencherLinha(mapa, plat, -12, 2, 2);
        PreencherLinha(mapa, plat, 4, 2, 4);
        PreencherLinha(mapa, plat, -2, 3, 3);
    }

    private static void PreencherLinha(Tilemap mapa, TileBase tile, int xInicio, int y, int largura)
    {
        for (int i = 0; i < largura; i++)
            mapa.SetTile(new Vector3Int(xInicio + i, y, 0), tile);
    }

    private void PreencherDecoracao(Tilemap mapa)
    {
    }

    private void CriarSpawn()
    {
        GameObject spawn = GameObject.Find("SpawnPoint");
        if (spawn == null)
        {
            spawn = new GameObject("SpawnPoint");
            spawn.transform.SetParent(null);
        }

        spawn.transform.position = spawnPosition;
    }

    private void CriarBossSpawnMarcador()
    {
        if (transform.Find("BossSpawnPoint") != null)
            return;

        GameObject boss = new GameObject("BossSpawnPoint");
        boss.transform.SetParent(transform);
        boss.transform.position = bossSpawnPosition;

        SpriteRenderer sr = boss.AddComponent<SpriteRenderer>();
        sr.sprite = CriarSpriteMarcador();
        sr.color = new Color(0.85f, 0.15f, 0.2f, 0.75f);
        sr.sortingOrder = 6;
    }

    private void CriarLimitesArena()
    {
        CriarParedeInvisible("Limite_Esquerdo", new Vector2(-17.5f, 4f), new Vector2(1f, 16f));
        CriarParedeInvisible("Limite_Direito", new Vector2(17.5f, 4f), new Vector2(1f, 16f));
    }

    private void CriarParedeInvisible(string nome, Vector2 posicao, Vector2 tamanho)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(transform);
        go.transform.position = posicao;
        go.layer = LayerChao;

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = tamanho;
    }

    private static Sprite CriarSpriteMarcador()
    {
        Texture2D tex = new Texture2D(12, 12);
        Color c = Color.white;
        for (int y = 0; y < 12; y++)
            for (int x = 0; x < 12; x++)
                tex.SetPixel(x, y, c);

        tex.filterMode = FilterMode.Point;
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 12, 12), new Vector2(0.5f, 0.2f), 12f);
    }
}
