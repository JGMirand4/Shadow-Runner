#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class ShadeflitPrefabPopulator
{
    [MenuItem("Shadow Hunter/Criar Prefab Shadeflit")]
    public static void CriarOuAtualizarPrefab()
    {
        ShadeflitAssetUtility.CriarPrefab();
        Debug.Log("[Shadeflit] Prefab criado/atualizado em " + ShadeflitAssetUtility.CaminhoPrefab);
    }
}
#endif
