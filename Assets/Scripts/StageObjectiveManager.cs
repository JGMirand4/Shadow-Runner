using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class StageObjectiveManager : MonoBehaviour
{
    public enum TrackingMode
    {
        ManualEnemyList,
        EnemyTag,
        EnemyLayer,
        MorcegoSpawner,
        GameManagerWaveCleared
    }

    [Header("Objetivo")]
    [SerializeField] private GameObject targetObjective;
    [SerializeField] private bool startObjectiveDisabled = true;

    [Header("Condicao de Vitoria")]
    [SerializeField] private TrackingMode trackingMode = TrackingMode.EnemyTag;
    [SerializeField] private string enemyTag = "Inimigo";
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private List<GameObject> manualEnemyList = new List<GameObject>();
    [SerializeField] private MorcegoSpawner morcegoSpawner;
    [SerializeField] private int requiredEnemyKills = -1;

    [Header("HUD")]
    [SerializeField] private TMP_Text hudMessageText;
    [SerializeField] private string victoryMessage = "Caminho Livre!";
    [SerializeField] private float messageDisplayDuration = 3f;

    [Header("Debug")]
    [SerializeField] private bool logObjectiveEvents = true;

    private bool objectiveCompleted;
    private float messageHideTime = -1f;
    private string hudMessageOriginal;

    public bool ObjectiveCompleted => objectiveCompleted;
    public GameObject TargetObjective => targetObjective;

    private void Awake()
    {
        if (targetObjective != null && startObjectiveDisabled)
            targetObjective.SetActive(false);

        if (hudMessageText != null)
            hudMessageOriginal = hudMessageText.text;
    }

    private void Start()
    {
        if (morcegoSpawner == null)
            morcegoSpawner = FindFirstObjectByType<MorcegoSpawner>();
    }

    private void Update()
    {
        if (!objectiveCompleted && IsVictoryConditionMet())
            CompleteObjective();

        if (messageHideTime > 0f && Time.time >= messageHideTime)
        {
            messageHideTime = -1f;

            if (hudMessageText != null)
                hudMessageText.text = hudMessageOriginal;
        }
    }

    public void RegisterEnemyDefeated()
    {
        if (objectiveCompleted || trackingMode != TrackingMode.GameManagerWaveCleared)
            return;

        if (requiredEnemyKills > 0 && GameManager.Instance != null
            && GameManager.Instance.MorcegosDerrotados >= requiredEnemyKills)
        {
            CompleteObjective();
        }
    }

    public void ForceCompleteObjective()
    {
        CompleteObjective();
    }

    public void ConfigurarPortal(MorcegoSpawner spawner, GameObject portal)
    {
        morcegoSpawner = spawner;
        targetObjective = portal;
        trackingMode = TrackingMode.MorcegoSpawner;
        objectiveCompleted = false;

        if (targetObjective != null && startObjectiveDisabled)
            targetObjective.SetActive(false);
    }

    private bool IsVictoryConditionMet()
    {
        int remaining = CountRemainingEnemies();

        if (requiredEnemyKills > 0)
            return remaining <= 0 && GetDefeatedCount() >= requiredEnemyKills;

        return remaining <= 0;
    }

    private int CountRemainingEnemies()
    {
        switch (trackingMode)
        {
            case TrackingMode.ManualEnemyList:
                manualEnemyList.RemoveAll(enemy => enemy == null);
                return manualEnemyList.Count;

            case TrackingMode.EnemyTag:
                if (string.IsNullOrEmpty(enemyTag))
                    return 0;
                return GameObject.FindGameObjectsWithTag(enemyTag).Length;

            case TrackingMode.EnemyLayer:
                if (enemyLayer.value == 0)
                    return 0;
                return CountObjectsOnLayer(enemyLayer);

            case TrackingMode.MorcegoSpawner:
                if (morcegoSpawner == null)
                    return 0;
                return morcegoSpawner.InimigosRestantes;

            case TrackingMode.GameManagerWaveCleared:
                if (requiredEnemyKills > 0 && GameManager.Instance != null)
                    return Mathf.Max(0, requiredEnemyKills - GameManager.Instance.MorcegosDerrotados);
                return CountRemainingEnemiesByTagOrLayer();

            default:
                return 0;
        }
    }

    private int CountRemainingEnemiesByTagOrLayer()
    {
        if (!string.IsNullOrEmpty(enemyTag))
            return GameObject.FindGameObjectsWithTag(enemyTag).Length;

        if (enemyLayer.value != 0)
            return CountObjectsOnLayer(enemyLayer);

        return 0;
    }

    private int GetDefeatedCount()
    {
        if (GameManager.Instance != null)
            return GameManager.Instance.MorcegosDerrotados;

        return 0;
    }

    private static int CountObjectsOnLayer(LayerMask layerMask)
    {
        int count = 0;
        ShadowCreatureAI[] creatures = FindObjectsByType<ShadowCreatureAI>(FindObjectsSortMode.None);

        foreach (ShadowCreatureAI creature in creatures)
        {
            if (creature == null || !creature.isActiveAndEnabled)
                continue;

            if ((layerMask.value & (1 << creature.gameObject.layer)) != 0)
                count++;
        }

        MorcegoPatrulhaController[] bats = FindObjectsByType<MorcegoPatrulhaController>(FindObjectsSortMode.None);

        foreach (MorcegoPatrulhaController bat in bats)
        {
            if (bat == null || !bat.isActiveAndEnabled)
                continue;

            if ((layerMask.value & (1 << bat.gameObject.layer)) != 0)
                count++;
        }

        return count;
    }

    private void CompleteObjective()
    {
        if (objectiveCompleted)
            return;

        objectiveCompleted = true;

        if (targetObjective != null)
            targetObjective.SetActive(true);

        ShowHudMessage(victoryMessage);

        if (logObjectiveEvents)
            Debug.Log("[StageObjectiveManager] Condicao cumprida. TargetObjective ativado.");
    }

    private void ShowHudMessage(string message)
    {
        if (hudMessageText == null)
        {
            if (logObjectiveEvents)
                Debug.LogWarning("[StageObjectiveManager] hudMessageText nao configurado.");
            return;
        }

        if (string.IsNullOrEmpty(hudMessageOriginal))
            hudMessageOriginal = hudMessageText.text;

        hudMessageText.text = message;

        if (messageDisplayDuration > 0f)
            messageHideTime = Time.time + messageDisplayDuration;
    }
}
