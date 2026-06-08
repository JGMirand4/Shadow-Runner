#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LevelSceneBaker
{
    [MenuItem("Shadow Hunter/Estender SampleScene")]
    public static void EstenderSampleScene()
    {
        SampleSceneExtension extensao = Object.FindFirstObjectByType<SampleSceneExtension>();
        if (extensao == null)
        {
            Debug.LogError("[LevelSceneBaker] SampleSceneExtension nao encontrado na cena aberta.");
            return;
        }

        extensao.BakeNoEditor();
        Debug.Log("[LevelSceneBaker] SampleScene estendida. Salve a cena (Ctrl+S) para persistir.");
    }

    [MenuItem("Shadow Hunter/Reconstruir Arena Boss (Level1)")]
    public static void ReconstruirArenaBoss()
    {
        Level1Layout layout = Object.FindFirstObjectByType<Level1Layout>();
        if (layout == null)
        {
            Debug.LogError("[LevelSceneBaker] Level1Layout nao encontrado na cena aberta.");
            return;
        }

        layout.BakeNoEditor();
        Debug.Log("[LevelSceneBaker] Arena boss reconstruida. Salve a cena (Ctrl+S) para persistir.");
    }

    [InitializeOnLoadMethod]
    private static void RegistrarBakeAoAbrirCena()
    {
        EditorSceneManager.sceneOpened += OnSceneOpened;
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (Application.isPlaying)
            return;

        EditorApplication.delayCall += () => BakeCenaAberta(scene);
    }

    private static void BakeCenaAberta(Scene scene)
    {
        if (!scene.IsValid() || Application.isPlaying)
            return;

        if (scene.name == "SampleScene")
        {
            SampleSceneExtension extensao = Object.FindFirstObjectByType<SampleSceneExtension>();
            extensao?.BakeNoEditor();
        }
        else if (scene.name == "Level1")
        {
            Level1Layout layout = Object.FindFirstObjectByType<Level1Layout>();
            layout?.BakeNoEditor();
        }
    }
}
#endif
