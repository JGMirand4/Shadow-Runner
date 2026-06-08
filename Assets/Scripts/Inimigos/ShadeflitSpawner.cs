using System.Collections;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class ShadeflitSpawner : MonoBehaviour
{
    [SerializeField] private GameObject shadeflitPrefab;
    [SerializeField] private float alturaSpawnInicial = 25f;

    private void Awake() => GarantirPrefab();

    private void Start() => StartCoroutine(SpawnarAposTerrenoPronto());

    private IEnumerator SpawnarAposTerrenoPronto()
    {
        yield return new WaitForFixedUpdate();
        yield return null;
        Physics2D.SyncTransforms();

        if (shadeflitPrefab == null)
        {
            Debug.LogWarning("[ShadeflitSpawner] Prefab do Shadeflit nao encontrado.");
            yield break;
        }

        foreach (float posicaoX in ObterPosicoesX())
        {
            Vector3 posicao = new Vector3(posicaoX, alturaSpawnInicial, 0f);
            GameObject instancia = Instantiate(shadeflitPrefab, posicao, Quaternion.identity);
            AlinharInstanciaNoChao(instancia);
        }
    }

    private void GarantirPrefab()
    {
#if UNITY_EDITOR
        ShadeflitAssetUtility.GarantirPrefab();
        if (shadeflitPrefab == null)
            shadeflitPrefab = ShadeflitAssetUtility.CarregarPrefab();
#endif
    }

    private static float[] ObterPosicoesX()
    {
        return new[] { 8f, 18f, 28f, 38f, 50f, 72f };
    }

    private static void AlinharInstanciaNoChao(GameObject instancia)
    {
        if (instancia == null)
            return;

        SpriteRenderer sprite = instancia.GetComponent<SpriteRenderer>();
        BoxCollider2D colisorPes = instancia.GetComponent<BoxCollider2D>();
        Rigidbody2D rb = instancia.GetComponent<Rigidbody2D>();

        if (rb != null)
            rb.bodyType = RigidbodyType2D.Kinematic;

        TerrenoAlinhamento.AlinharNoChao(instancia.transform, sprite, colisorPes, 30f, 0.08f);

        if (rb != null)
        {
            rb.position = instancia.transform.position;
            rb.linearVelocity = Vector2.zero;
        }
    }
}
