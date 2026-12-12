
using UnityEngine;

public class WaveManager : MonoBehaviour
{
    [Header("引用")]
    public EnemySpawner enemySpawner;
    public UpgradeUI upgradeUI;
    public DungeonPointGenerator dungeonPointGenerator;

    [Header("波次设置")]
    public int currentWave = 1;
    public int baseEnemyCount = 5;
    public int additionalEnemiesPerWave = 3;

    [Header("运行时数据")]
    public int plannedEnemyCount;
    public int spawnedEnemyCount;
    public int aliveEnemyCount;

    public bool isWaveActive = false;
    public bool isWaveCompleted = false;
    public bool isWaitingForUpgrade = false;

    private bool isSubscribed = false;

    public void StartWave()
    {
        if (isWaveActive)
        {
            Debug.LogWarning("当前波次尚未结束！");
            return;
        }

        if (isWaitingForUpgrade)
        {
            Debug.LogWarning("请先完成强化卡选择！");
            return;
        }

        if (enemySpawner == null)
        {
            Debug.LogError("WaveManager：没有设置 EnemySpawner！");
            return;
        }

        if (enemySpawner.HasSpawned || enemySpawner.IsSpawning)
        {
            Debug.LogWarning("EnemySpawner 正在生成或已有敌人，请先清理！");
            return;
        }

        plannedEnemyCount = baseEnemyCount +
            (currentWave - 1) * additionalEnemiesPerWave;

        spawnedEnemyCount = 0;
        aliveEnemyCount = 0;

        isWaveActive = true;
        isWaveCompleted = false;

        // 根据当前波次抽取一次精英敌人出现概率
        enemySpawner.ConfigureEliteSpawnForWave(currentWave);

        EnemyHealth.OnEnemyKilled += HandleEnemyKilled;
        enemySpawner.OnEnemySpawned += HandleEnemySpawned;
        enemySpawner.OnSpawningFinished += HandleSpawningFinished;

        isSubscribed = true;

        Debug.Log(
            "第 " + currentWave +
            " 波开始！计划生成：" + plannedEnemyCount
        );

        enemySpawner.StartBatchSpawning(
            plannedEnemyCount,
            enemySpawner.batchSize,
            enemySpawner.batchInterval
        );

        if (!enemySpawner.HasSpawned && !enemySpawner.IsSpawning)
        {
            Debug.LogError("波次启动失败，请检查 EnemySpawner 设置！");
            UnsubscribeEvents();
            isWaveActive = false;
        }
    }

    private void HandleEnemySpawned()
    {
        if (!isWaveActive)
            return;

        spawnedEnemyCount++;
        aliveEnemyCount++;

        Debug.Log(
            "敌人生成！已生成：" + spawnedEnemyCount +
            "，当前存活：" + aliveEnemyCount
        );
    }

    private void HandleEnemyKilled()
    {
        if (!isWaveActive)
            return;

        aliveEnemyCount = Mathf.Max(0, aliveEnemyCount - 1);

        Debug.Log(
            "敌人死亡！当前存活敌人数：" + aliveEnemyCount
        );

        CheckWaveCompleted();
    }

    private void HandleSpawningFinished()
    {
        Debug.Log(
            "本波敌人生成结束！实际生成：" + spawnedEnemyCount +
            "，计划生成：" + plannedEnemyCount
        );

        if (spawnedEnemyCount < plannedEnemyCount)
        {
            Debug.LogError(
                "敌人生成数量不足！请检查采样点数量和安全检查设置。"
            );

            isWaveActive = false;
            UnsubscribeEvents();
            enemySpawner.ClearEnemies();
            return;
        }

        CheckWaveCompleted();
    }

    private void CheckWaveCompleted()
    {
        if (!isWaveActive || isWaveCompleted)
            return;

        if (spawnedEnemyCount >= plannedEnemyCount &&
            !enemySpawner.IsSpawning &&
            aliveEnemyCount == 0)
        {
            CompleteWave();
        }
    }

    private void CompleteWave()
    {
        isWaveCompleted = true;
        isWaveActive = false;

        UnsubscribeEvents();

        Debug.Log("第 " + currentWave + " 波完成！");

        enemySpawner.ClearEnemies();

        currentWave++;

        if (upgradeUI == null)
        {
            Debug.LogError("WaveManager：没有设置 UpgradeUI 引用！");
            return;
        }

        isWaitingForUpgrade = true;

        Debug.Log("等待玩家选择强化卡……");

        upgradeUI.ShowUpgradePanel();
    }

    public void OnUpgradeSelected()
    {
        if (!isWaitingForUpgrade)
        {
            Debug.LogWarning("当前并不处于等待强化选择的状态！");
            return;
        }

        isWaitingForUpgrade = false;

        if (dungeonPointGenerator == null)
        {
            Debug.LogError("WaveManager 没有设置 DungeonPointGenerator 引用！");
            return;
        }

        dungeonPointGenerator.SpawnExit();

        Debug.Log("强化选择完成，传送门已生成！");
    }

    private void UnsubscribeEvents()
    {
        if (!isSubscribed)
            return;

        EnemyHealth.OnEnemyKilled -= HandleEnemyKilled;
        enemySpawner.OnEnemySpawned -= HandleEnemySpawned;
        enemySpawner.OnSpawningFinished -= HandleSpawningFinished;

        isSubscribed = false;
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    [ContextMenu("测试开始波次")]
    private void TestStartWave()
    {
        StartWave();
    }
}
