using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using TMPro;

public class WaveManager : MonoBehaviour
{
    public EnemySpawner enemySpawner;
    public UpgradeUI upgradeUI;
    public DungeonPointGenerator dungeonPointGenerator;
    public PlayerHealth playerHealth;

    [Header("Wave Settings")]
    public int currentWave = 1;
    public int baseEnemyCount = 4;
    public int earlyAdditionalEnemiesPerWave = 2;
    public int earlyGrowthThroughWave = 6;
    public int additionalEnemiesPerWave = 3;
    public float enemyHealthGrowthPerWave = 0.08f;

    [Header("Runtime Data")]
    public int plannedEnemyCount;
    public int spawnedEnemyCount;
    public int aliveEnemyCount;
    public float plannedEnemySupplyHp;
    public float estimatedPlayerDps;
    public float supplyToDpsRatio;

    public bool isWaveActive;
    public bool isWaveCompleted;
    public bool isWaitingForUpgrade;

    private bool isSubscribed;
    private float waveStartTime;
    private string runId;
    private string metricsPath;
    private bool deathRecorded;
    private TextMeshProUGUI waveLabel;

    public static float GetEnemyHealthMultiplier(int wave, float growthPerWave)
    {
        return 1f + Mathf.Max(0, wave - 1) * growthPerWave;
    }

    private void OnEnable()
    {
        PlayerHealth.OnPlayerDied += HandlePlayerDied;
    }

    private void Start()
    {
        PlayerHealthUI healthUI = FindFirstObjectByType<PlayerHealthUI>();
        Canvas hud = healthUI != null ? healthUI.GetComponent<Canvas>() : null;
        if (hud != null)
        {
            GameObject labelObject = new GameObject("Wave Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform rect = labelObject.GetComponent<RectTransform>();
            rect.SetParent(hud.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -24f);
            rect.sizeDelta = new Vector2(300f, 48f);
            waveLabel = labelObject.GetComponent<TextMeshProUGUI>();
            if (healthUI.healthText != null) waveLabel.font = healthUI.healthText.font;
            waveLabel.fontSize = 30f;
            waveLabel.alignment = TextAlignmentOptions.Center;
            waveLabel.color = Color.white;
            waveLabel.raycastTarget = false;
            waveLabel.text = "第 " + currentWave + " 波";
        }
        if (playerHealth == null && enemySpawner != null && enemySpawner.player != null)
            playerHealth = enemySpawner.player.GetComponent<PlayerHealth>();
    }

    private void Update()
    {
        if (waveLabel != null)
            waveLabel.text = "第 " + currentWave + " 波";
    }

    public void StartWave()
    {
        if (isWaveActive || isWaitingForUpgrade || enemySpawner == null)
            return;

        if (enemySpawner.HasSpawned || enemySpawner.IsSpawning)
        {
            Debug.LogWarning("Cannot start a wave while enemies are still present or spawning.");
            return;
        }

        if (playerHealth == null && enemySpawner.player != null)
            playerHealth = enemySpawner.player.GetComponent<PlayerHealth>();

        EnsureRunStarted();
        int earlySteps = Mathf.Min(Mathf.Max(0, currentWave - 1), Mathf.Max(0, earlyGrowthThroughWave - 1));
        int lateSteps = Mathf.Max(0, currentWave - earlyGrowthThroughWave);
        plannedEnemyCount = baseEnemyCount + earlySteps * earlyAdditionalEnemiesPerWave + lateSteps * additionalEnemiesPerWave;
        spawnedEnemyCount = 0;
        aliveEnemyCount = 0;
        isWaveActive = true;
        isWaveCompleted = false;

        float healthMultiplier = GetEnemyHealthMultiplier(currentWave, enemyHealthGrowthPerWave);
        enemySpawner.ConfigureEliteSpawnForWave(currentWave, healthMultiplier);
        plannedEnemySupplyHp = enemySpawner.EstimateWaveSupplyHp(plannedEnemyCount);
        estimatedPlayerDps = GetEstimatedPlayerDps();
        supplyToDpsRatio = estimatedPlayerDps > 0f ? plannedEnemySupplyHp / estimatedPlayerDps : 0f;

        EnemyHealth.OnEnemyKilled += HandleEnemyKilled;
        enemySpawner.OnEnemySpawned += HandleEnemySpawned;
        enemySpawner.OnSpawningFinished += HandleSpawningFinished;
        isSubscribed = true;

        waveStartTime = Time.time;
        enemySpawner.StartBatchSpawning(plannedEnemyCount, enemySpawner.batchSize, enemySpawner.batchInterval);

        if (!enemySpawner.HasSpawned && !enemySpawner.IsSpawning)
        {
            UnsubscribeEvents();
            isWaveActive = false;
            Debug.LogError("Wave start failed. Check EnemySpawner references and settings.");
        }
    }

    private void EnsureRunStarted()
    {
        if (!string.IsNullOrEmpty(runId))
            return;

        runId = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
            + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
        metricsPath = TestDataPaths.GetFilePath("wave_difficulty_runs.csv");
        deathRecorded = false;
    }

    private void HandleEnemySpawned()
    {
        if (!isWaveActive) return;
        spawnedEnemyCount++;
        aliveEnemyCount++;
    }

    private void HandleEnemyKilled()
    {
        if (!isWaveActive) return;
        aliveEnemyCount = Mathf.Max(0, aliveEnemyCount - 1);
        CheckWaveCompleted();
    }

    private void HandleSpawningFinished()
    {
        if (spawnedEnemyCount < plannedEnemyCount)
        {
            Debug.LogError("EnemySpawner could not spawn the planned wave count. Check available spawn points.");
            isWaveActive = false;
            UnsubscribeEvents();
            enemySpawner.ClearEnemies();
            return;
        }
        plannedEnemySupplyHp = enemySpawner.SpawnedHealthTotal;
        supplyToDpsRatio = estimatedPlayerDps > 0f ? plannedEnemySupplyHp / estimatedPlayerDps : 0f;
        CheckWaveCompleted();
    }

    private void CheckWaveCompleted()
    {
        if (!isWaveActive || isWaveCompleted) return;
        if (spawnedEnemyCount >= plannedEnemyCount && !enemySpawner.IsSpawning && aliveEnemyCount == 0)
            CompleteWave();
    }

    private void CompleteWave()
    {
        float clearTime = Mathf.Max(0f, Time.time - waveStartTime);
        float remainingHp = playerHealth != null && playerHealth.MaxHealth > 0f
            ? Mathf.Clamp01(playerHealth.CurrentHealth / playerHealth.MaxHealth) * 100f
            : 0f;

        isWaveCompleted = true;
        isWaveActive = false;
        UnsubscribeEvents();
        WriteMetric("WAVE_CLEAR", currentWave, clearTime, remainingHp, 0);
        Debug.LogFormat("Wave {0}: supply HP {1:F1}, estimated DPS {2:F1}, supply/DPS {3:F2}, clear {4:F1}s, player HP {5:F1}%",
            currentWave, plannedEnemySupplyHp, estimatedPlayerDps, supplyToDpsRatio, clearTime, remainingHp);

        enemySpawner.ClearEnemies();
        currentWave++;

        if (upgradeUI == null)
        {
            Debug.LogError("UpgradeUI is not assigned.");
            return;
        }
        isWaitingForUpgrade = true;
        upgradeUI.ShowUpgradePanel();
    }

    private float GetEstimatedPlayerDps()
    {
        if (enemySpawner == null || enemySpawner.player == null) return 0f;
        PlayerFire playerFire = enemySpawner.player.GetComponent<PlayerFire>();
        return playerFire != null ? playerFire.EstimatedSustainedDps : 0f;
    }

    private void HandlePlayerDied()
    {
        if (string.IsNullOrEmpty(runId) || deathRecorded) return;
        deathRecorded = true;
        float elapsed = isWaveActive ? Mathf.Max(0f, Time.time - waveStartTime) : 0f;
        WriteMetric("PLAYER_DEATH", currentWave, elapsed, 0f, currentWave);
        Debug.Log("Difficulty metrics saved. Death wave: " + currentWave + ", file: " + metricsPath);
    }

    private void WriteMetric(string eventType, int wave, float clearTime, float remainingHpPercent, int deathWave)
    {
        try
        {
            EnsureRunStarted();
            bool writeHeader = !File.Exists(metricsPath);
            using (StreamWriter writer = new StreamWriter(metricsPath, true, new UTF8Encoding(false)))
            {
                if (writeHeader)
                    writer.WriteLine("runId,event,wave,enemyCount,eliteCount,supplyHp,estimatedPlayerDps,supplyToDpsRatio,clearTimeSeconds,playerHpRemainingPercent,deathWave");

                writer.WriteLine(string.Join(",",
                    runId,
                    eventType,
                    wave.ToString(CultureInfo.InvariantCulture),
                    plannedEnemyCount.ToString(CultureInfo.InvariantCulture),
                    enemySpawner != null ? enemySpawner.PlannedEliteCount.ToString(CultureInfo.InvariantCulture) : "0",
                    plannedEnemySupplyHp.ToString("F2", CultureInfo.InvariantCulture),
                    estimatedPlayerDps.ToString("F2", CultureInfo.InvariantCulture),
                    supplyToDpsRatio.ToString("F3", CultureInfo.InvariantCulture),
                    clearTime.ToString("F2", CultureInfo.InvariantCulture),
                    remainingHpPercent.ToString("F1", CultureInfo.InvariantCulture),
                    deathWave > 0 ? deathWave.ToString(CultureInfo.InvariantCulture) : ""));
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Could not write difficulty metrics: " + exception.Message);
        }
    }

    public void OnUpgradeSelected()
    {
        if (!isWaitingForUpgrade) return;
        isWaitingForUpgrade = false;
        if (dungeonPointGenerator == null)
        {
            Debug.LogError("DungeonPointGenerator is not assigned.");
            return;
        }
        dungeonPointGenerator.SpawnExit();
    }

    private void UnsubscribeEvents()
    {
        if (!isSubscribed) return;
        EnemyHealth.OnEnemyKilled -= HandleEnemyKilled;
        enemySpawner.OnEnemySpawned -= HandleEnemySpawned;
        enemySpawner.OnSpawningFinished -= HandleSpawningFinished;
        isSubscribed = false;
    }

    private void OnDisable()
    {
        PlayerHealth.OnPlayerDied -= HandlePlayerDied;
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    [ContextMenu("Test Start Wave")]
    private void TestStartWave()
    {
        StartWave();
    }
}
