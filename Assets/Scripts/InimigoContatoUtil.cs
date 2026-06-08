using UnityEngine;

public static class InimigoContatoUtil
{
    public static bool PodeCausarDanoCorpoACorpo(Collider2D colisorCorpo, Collider2D playerCollider)
        => PodeCausarDanoCorpoACorpo(colisorCorpo, null, playerCollider);

    public static bool PodeCausarDanoCorpoACorpo(
        Collider2D colisorCorpo,
        Collider2D hurtbox,
        Collider2D playerCollider)
    {
        if (colisorCorpo == null || playerCollider == null)
            return false;

        if (!EstaNoMesmoNivel(colisorCorpo, playerCollider))
            return false;

        Bounds jogador = playerCollider.bounds;
        Bounds inimigo = hurtbox != null ? hurtbox.bounds : colisorCorpo.bounds;
        return EstaoProximos(inimigo, jogador);
    }

    public static bool EstaNoMesmoNivel(Collider2D colisorCorpo, Collider2D playerCollider)
    {
        if (colisorCorpo == null || playerCollider == null)
            return false;

        Bounds inimigo = colisorCorpo.bounds;
        Bounds jogador = playerCollider.bounds;

        float peInimigo = inimigo.min.y;
        float peJogador = jogador.min.y;
        if (Mathf.Abs(peJogador - peInimigo) > 1.1f)
            return false;

        if (jogador.min.y > inimigo.max.y + 0.4f)
            return false;

        return true;
    }

    private static bool EstaoProximos(Bounds inimigo, Bounds jogador)
    {
        const float padding = 0.4f;
        Bounds expandido = new Bounds(
            inimigo.center,
            inimigo.size + new Vector3(padding * 2f, padding * 2f, 0f));

        if (expandido.Intersects(jogador))
            return true;

        float distX = Mathf.Abs(inimigo.center.x - jogador.center.x);
        float limiteX = inimigo.extents.x + jogador.extents.x + 0.55f;
        if (distX > limiteX)
            return false;

        float distY = Mathf.Abs(inimigo.center.y - jogador.center.y);
        return distY <= inimigo.extents.y + jogador.extents.y + 0.75f;
    }
}
