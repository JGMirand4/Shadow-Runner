using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class StageExitTrigger : MonoBehaviour
{
    public enum SceneLoadMode
    {
        ByName,
        ByBuildIndex
    }

    [Header("Cena de Destino")]
    [SerializeField] private SceneLoadMode loadMode = SceneLoadMode.ByName;
    [SerializeField] private string nextSceneName;
    [SerializeField] private int nextSceneBuildIndex;

    [Header("Filtro")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool requireObjectiveCompleted = true;
    [SerializeField] private StageObjectiveManager stageObjectiveManager;

    [Header("Comportamento")]
    [SerializeField] private bool loadOnlyOnce = true;

    private bool alreadyLoaded;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
            col.isTrigger = true;

        if (stageObjectiveManager == null)
            stageObjectiveManager = FindFirstObjectByType<StageObjectiveManager>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (alreadyLoaded && loadOnlyOnce)
            return;

        if (!other.CompareTag(playerTag))
            return;

        if (requireObjectiveCompleted && stageObjectiveManager != null && !stageObjectiveManager.ObjectiveCompleted)
            return;

        LoadNextScene();
    }

    public void Configurar(string cena, bool exigirObjetivo = false, StageObjectiveManager manager = null)
    {
        loadMode = SceneLoadMode.ByName;
        nextSceneName = cena;
        requireObjectiveCompleted = exigirObjetivo;

        if (manager != null)
            stageObjectiveManager = manager;
    }

    public void LoadNextScene()
    {
        if (alreadyLoaded && loadOnlyOnce)
            return;

        alreadyLoaded = true;

        switch (loadMode)
        {
            case SceneLoadMode.ByBuildIndex:
                SceneManager.LoadScene(nextSceneBuildIndex);
                break;

            case SceneLoadMode.ByName:
            default:
                if (string.IsNullOrEmpty(nextSceneName))
                {
                    Debug.LogError("[StageExitTrigger] Nome da proxima cena nao configurado.");
                    alreadyLoaded = false;
                    return;
                }

                SceneManager.LoadScene(nextSceneName);
                break;
        }
    }
}
