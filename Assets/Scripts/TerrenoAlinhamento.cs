using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Alinha personagens e inimigos ao topo da superficie caminhavel (grama/plataforma).
/// Prioriza raycast na layer 6 (collider real do tilemap).
/// </summary>
public static class TerrenoAlinhamento
{
    public const int LayerChao = 6;
    public static readonly LayerMask CamadaChao = 1 << LayerChao;

    private static Tilemap tilemapCenario;

    public static float ObterTopoDoChao(float x, float origemY = 30f)
        => ObterTopoSuperficie(x, origemY);

    public static float ObterTopoSuperficie(float x, float origemY = 30f)
    {
        float topoRaycast = ObterTopoPorRaycast(x, origemY);
        if (!float.IsNegativeInfinity(topoRaycast))
            return topoRaycast;

        return ObterTopoPorTilemap(x);
    }

    public static float ObterAlturaVoo(float x, float alturaAcimaDoChao, float alturaMinima = 1.2f, float origemY = 30f)
    {
        float topo = ObterTopoSuperficie(x, origemY);
        if (float.IsNegativeInfinity(topo))
            return alturaAcimaDoChao;

        return topo + Mathf.Max(alturaMinima, alturaAcimaDoChao);
    }

    public static void AlinharPesNoChao(Transform alvo, Collider2D colisorPes, float origemY = 30f)
        => AlinharNoChao(alvo, null, colisorPes, origemY);

    public static void AlinharNoChao(
        Transform alvo,
        SpriteRenderer sprite,
        Collider2D colisorPes,
        float origemY = 30f,
        float margemAcima = 0.03f)
    {
        if (alvo == null)
            return;

        float topo = ObterTopoSuperficie(alvo.position.x, origemY);
        if (float.IsNegativeInfinity(topo))
            return;

        Physics2D.SyncTransforms();
        topo += margemAcima;

        float distanciaBaseAtePivot = ObterDistanciaBaseAtePivot(alvo, sprite, colisorPes);
        alvo.position = new Vector3(alvo.position.x, topo + distanciaBaseAtePivot, alvo.position.z);
        Physics2D.SyncTransforms();
    }

    public static float ObterDistanciaPeAoChao(Transform alvo, SpriteRenderer sprite, Collider2D colisorPes)
    {
        Physics2D.SyncTransforms();
        float baseY = ObterBaseY(alvo, sprite, colisorPes);
        float topo = ObterSuperficieSobPe(alvo.position.x, baseY);
        if (float.IsNegativeInfinity(topo))
            return 0f;

        return baseY - topo;
    }

    /// <summary>
    /// Superficie mais alta logo abaixo dos pes (evita puxar da plataforma para o chao).
    /// </summary>
    public static float ObterSuperficieSobPe(float x, float peY, float alcanceAcima = 1.2f)
    {
        Vector2 origem = new Vector2(x, peY + alcanceAcima);
        RaycastHit2D[] hits = Physics2D.RaycastAll(origem, Vector2.down, alcanceAcima + 2f, CamadaChao);
        float topo = float.NegativeInfinity;

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
                continue;

            if (hit.point.y > peY + 0.45f)
                continue;

            if (hit.point.y > topo)
                topo = hit.point.y;
        }

        if (!float.IsNegativeInfinity(topo))
            return topo;

        return ObterTopoSuperficie(x);
    }

    private static float ObterDistanciaBaseAtePivot(Transform alvo, SpriteRenderer sprite, Collider2D colisorPes)
    {
        float baseY = ObterBaseY(alvo, sprite, colisorPes);
        return alvo.position.y - baseY;
    }

    private static float ObterBaseY(Transform alvo, SpriteRenderer sprite, Collider2D colisorPes)
    {
        if (sprite != null && sprite.sprite != null)
            return sprite.bounds.min.y;

        if (colisorPes != null)
            return colisorPes.bounds.min.y;

        return alvo.position.y;
    }

    private static float ObterTopoPorRaycast(float x, float origemY)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(x, origemY), Vector2.down, 120f, CamadaChao);
        float topo = float.NegativeInfinity;

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
                continue;

            if (hit.point.y > topo)
                topo = hit.point.y;
        }

        return topo;
    }

    private static float ObterTopoPorTilemap(float x)
    {
        Tilemap mapa = ObterTilemapCenario();
        if (mapa == null)
            return float.NegativeInfinity;

        int cellX = mapa.WorldToCell(new Vector3(x, 0f, 0f)).x;
        BoundsInt bounds = mapa.cellBounds;
        float topo = float.NegativeInfinity;

        for (int y = bounds.yMax; y >= bounds.yMin; y--)
        {
            Vector3Int cell = new Vector3Int(cellX, y, 0);
            if (!mapa.HasTile(cell))
                continue;

            float topoCelula = ObterTopoCelula(mapa, cell);
            if (topoCelula > topo)
                topo = topoCelula;
        }

        return topo;
    }

    private static float ObterTopoCelula(Tilemap mapa, Vector3Int cell)
    {
        Vector3 centro = mapa.GetCellCenterWorld(cell);
        float halfY = mapa.layoutGrid.cellSize.y * Mathf.Abs(mapa.transform.lossyScale.y) * 0.5f;
        return centro.y + halfY;
    }

    private static Tilemap ObterTilemapCenario()
    {
        if (tilemapCenario != null)
            return tilemapCenario;

        GameObject cenario = GameObject.Find("Cenário Tilemap") ?? GameObject.Find("Cenario Tilemap");
        if (cenario != null)
            tilemapCenario = cenario.GetComponent<Tilemap>();

        return tilemapCenario;
    }
}
