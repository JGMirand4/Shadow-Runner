#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ShadowHunterSpriteAnimator))]
public class ShadowHunterSpriteAnimatorEditor : Editor
{
    private const string CaminhoAsepritePadrao = "Assets/SHADOW Series - The Blind Huntress/SHADOW Series - The Blind Huntress.aseprite";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        ShadowHunterSpriteAnimator animator = (ShadowHunterSpriteAnimator)target;

        EditorGUILayout.Space();
        if (GUILayout.Button("Popular animacoes do Aseprite"))
            ShadowHunterAsepritePopulator.PopularAnimator(animator, CaminhoAsepritePadrao);

        if (GUILayout.Button("Corrigir FPS dos clips (100 -> 10)"))
            CorrigirFpsClips(animator);

        IReadOnlyList<string> nomes = animator.ListarNomes();
        if (nomes.Count > 0)
        {
            EditorGUILayout.HelpBox(
                $"{nomes.Count} clips carregados.\n" +
                "Preview: 1-0, F1-F12, Q/E/R/T/Y/I/O/P (ordem alfabetica).\n" +
                "No Play Mode o Console lista qual tecla = qual clip.",
                MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox("Nenhuma animacao carregada. Clique no botao acima apos importar o arquivo .aseprite.", MessageType.Warning);
        }
    }

    private static void CorrigirFpsClips(ShadowHunterSpriteAnimator animator)
    {
        SerializedObject so = new SerializedObject(animator);
        SerializedProperty clipsProp = so.FindProperty("clips");
        SerializedProperty fpsPadraoProp = so.FindProperty("fpsPadrao");

        for (int i = 0; i < clipsProp.arraySize; i++)
        {
            SerializedProperty fpsProp = clipsProp.GetArrayElementAtIndex(i).FindPropertyRelative("fps");
            if (fpsProp.floatValue >= 50f)
                fpsProp.floatValue = fpsProp.floatValue / 10f;
        }

        if (fpsPadraoProp.floatValue > 12f)
            fpsPadraoProp.floatValue = 10f;

        so.ApplyModifiedProperties();
        animator.ReconstruirCache();
        EditorUtility.SetDirty(animator);
        Debug.Log("[Shadow Hunter] FPS dos clips ajustado para ~10.");
    }
}
#endif
