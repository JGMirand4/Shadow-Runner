using UnityEngine;

public class PlayerLimboKill : MonoBehaviour
{
    [SerializeField] private float limboY = -12f;
    [SerializeField] private bool usarPeDoPersonagem = true;
    [SerializeField] private Transform peDoPersonagem;

    private PlayerCombat playerCombat;
    private ShadowHunterCombat shadowCombat;
    private Movimento movimento;
    private ShadowHunterController shadowController;

    private void Awake()
    {
        playerCombat = GetComponent<PlayerCombat>();
        shadowCombat = GetComponent<ShadowHunterCombat>();
        movimento = GetComponent<Movimento>();
        shadowController = GetComponent<ShadowHunterController>();

        if (peDoPersonagem == null)
            peDoPersonagem = transform.Find("PeDoPersonagem");

        if (peDoPersonagem == null)
            peDoPersonagem = transform.Find("GroundCheck");
    }

    private void Update()
    {
        if (EstaMorto())
            return;

        float altura = ObterAlturaMonitorada();

        if (altura < limboY)
            MorrerPorLimbo();
    }

    private bool EstaMorto()
    {
        if (shadowCombat != null)
            return shadowCombat.IsDead;

        if (playerCombat != null)
            return playerCombat.IsDead;

        return false;
    }

    private void MorrerPorLimbo()
    {
        if (shadowCombat != null)
            shadowCombat.MorrerPorLimbo();
        else if (playerCombat != null)
            playerCombat.MorrerPorLimbo();
    }

    private float ObterAlturaMonitorada()
    {
        if (usarPeDoPersonagem && shadowController != null)
            return shadowController.AlturaDoPe();

        if (usarPeDoPersonagem && movimento != null)
            return movimento.AlturaDoPe();

        if (peDoPersonagem != null)
            return peDoPersonagem.position.y;

        return transform.position.y;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.35f);
        Vector3 origem = peDoPersonagem != null ? peDoPersonagem.position : transform.position;
        Gizmos.DrawLine(new Vector3(origem.x - 3f, limboY, 0f), new Vector3(origem.x + 3f, limboY, 0f));
    }
}
