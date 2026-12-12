
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("引用")]
    public PoissonDiskSampler poissonDiskSampler;
    public GameObject enemyPrefab;
    public GameObject rangedEnemyPrefab;
    public GameObject rangedBulletPrefab;
    public GameObject eliteEnemyPrefab;

    public Transform player;
    public AStarPathfinder pathfinder;

    [Range(0f, 1f)]
    public float rangedEnemySpawnChance = 0.25f;

    [Header("精英敌人设置")]
    [Range(0f, 1f)]
    public float eliteSpawnChance = 0f;

    private bool shouldSpawnEliteThisWave = false;
    private bool hasSpawnedEliteThisWave = false;

    [Header("生成设置")]
    public int spawnCount = 5;
    public float spawnHeight = 1f;
    public bool spawnOnStart = false;

    [Header("分批生成设置")]
    public int batchSize = 2;
    public float batchInterval = 2f;

    [Header("安全检查")]
    public float checkRadius = 0.45f;
    public float checkBottom = 0.45f;
    public float checkTop = 1.55f;

    private List<Vector3> availablePositions = new List<Vector3>();
    private List<GameObject> spawnedEnemies = new List<GameObject>();

    private bool hasSpawned = false;
    private bool isSpawning = false;
    private Coroutine spawnCoroutine;

    public event Action OnEnemySpawned;
    public event Action OnSpawningFinished;

    public int SpawnedEnemyCount => spawnedEnemies.Count;
    public bool HasSpawned => hasSpawned;
    public bool IsSpawning => isSpawning;

    void Start()
    {
        if (spawnOnStart)
        {
            SpawnEnemies();
        }
    }

    // 根据当前波次配置精英敌人出现概率
    public void ConfigureEliteSpawnForWave(int wave)
    {
        hasSpawnedEliteThisWave = false;
        shouldSpawnEliteThisWave = false;

        if (eliteEnemyPrefab == null)
        {
            Debug.LogWarning("没有设置 Elite Enemy Prefab，本波不会生成精英敌人！");
            return;
        }

        if (wave <= 1)
            eliteSpawnChance = 0f;
        else if (wave == 2)
            eliteSpawnChance = 0.20f;
        else if (wave == 3)
            eliteSpawnChance = 0.35f;
        else if (wave == 4)
            eliteSpawnChance = 0.50f;
        else if (wave == 5)
            eliteSpawnChance = 0.65f;
        else
            eliteSpawnChance = 0.75f;

        shouldSpawnEliteThisWave =
            UnityEngine.Random.value < eliteSpawnChance;

        Debug.Log(
            "第 " + wave + " 波精英出现概率：" +
            (eliteSpawnChance * 100f) + "%，本波是否生成精英：" +
            (shouldSpawnEliteThisWave ? "是" : "否")
        );
    }

    public void SpawnEnemies()
    {
        if (!PrepareSpawning())
            return;

        int successCount = 0;
        int rejectedCount = 0;

        int targetCount = Mathf.Min(
            spawnCount,
            availablePositions.Count
        );

        while (successCount < targetCount &&
               availablePositions.Count > 0)
        {
            if (TrySpawnOne())
                successCount++;
            else
                rejectedCount++;
        }

        hasSpawned = true;

        Debug.Log(
            "敌人生成完成！成功生成：" + successCount +
            "，安全检查过滤：" + rejectedCount
        );
    }

    public void StartBatchSpawning(
        int totalCount,
        int requestedBatchSize,
        float interval
    )
    {
        if (!PrepareSpawning())
            return;

        if (requestedBatchSize <= 0)
        {
            Debug.LogError("每批生成数量必须大于0！");
            return;
        }

        hasSpawned = true;
        isSpawning = true;

        spawnCoroutine = StartCoroutine(
            BatchSpawnCoroutine(
                totalCount,
                requestedBatchSize,
                interval
            )
        );
    }

    private bool PrepareSpawning()
    {
        if (hasSpawned || isSpawning)
        {
            Debug.LogWarning("EnemySpawner 已经开始生成，请先清理！");
            return false;
        }

        if (poissonDiskSampler == null ||
            enemyPrefab == null ||
            player == null)
        {
            Debug.LogError("EnemySpawner：请检查 Inspector 中的引用！");
            return false;
        }

        List<Vector3> samplePositions =
            poissonDiskSampler.samplePositions;

        if (samplePositions == null || samplePositions.Count == 0)
        {
            Debug.LogError("EnemySpawner：没有可用的采样点！");
            return false;
        }

        availablePositions.Clear();
        availablePositions.AddRange(samplePositions);

        Physics.SyncTransforms();
        return true;
    }

    private IEnumerator BatchSpawnCoroutine(
        int totalCount,
        int requestedBatchSize,
        float interval
    )
    {
        int rejectedCount = 0;

        int targetCount = Mathf.Min(
            totalCount,
            availablePositions.Count
        );

        while (spawnedEnemies.Count < targetCount &&
               availablePositions.Count > 0)
        {
            int batchSuccessCount = 0;

            while (batchSuccessCount < requestedBatchSize &&
                   spawnedEnemies.Count < targetCount &&
                   availablePositions.Count > 0)
            {
                if (TrySpawnOne())
                {
                    batchSuccessCount++;
                }
                else
                {
                    rejectedCount++;
                }
            }

            Debug.Log(
                "本批次生成 " + batchSuccessCount +
                " 个敌人，当前累计：" + spawnedEnemies.Count
            );

            if (spawnedEnemies.Count < targetCount &&
                availablePositions.Count > 0 &&
                interval > 0f)
            {
                yield return new WaitForSeconds(interval);
            }
        }

        isSpawning = false;
        spawnCoroutine = null;

        Debug.Log(
            "分批生成结束！目标数量：" + totalCount +
            "，实际生成：" + spawnedEnemies.Count +
            "，安全检查过滤：" + rejectedCount
        );

        if (spawnedEnemies.Count < totalCount)
        {
            Debug.LogError("实际生成数量不足，请检查采样点数量和安全检查设置！");
        }

        OnSpawningFinished?.Invoke();
    }

    private bool TrySpawnOne()
    {
        if (availablePositions.Count == 0)
            return false;

        int randomIndex = UnityEngine.Random.Range(
            0,
            availablePositions.Count
        );

        Vector3 spawnPosition =
            availablePositions[randomIndex];

        availablePositions.RemoveAt(randomIndex);

        spawnPosition.y = spawnHeight;

        if (!IsSpawnPositionSafe(spawnPosition))
            return false;

        GameObject selectedPrefab = enemyPrefab;

        // 本波抽中精英时，第一个成功生成的位置优先生成精英
        if (shouldSpawnEliteThisWave &&
            !hasSpawnedEliteThisWave &&
            eliteEnemyPrefab != null)
        {
            selectedPrefab = eliteEnemyPrefab;
        }
        else if (rangedEnemyPrefab != null &&
                 UnityEngine.Random.value < rangedEnemySpawnChance)
        {
            selectedPrefab = rangedEnemyPrefab;
        }

        GameObject enemy = Instantiate(
            selectedPrefab,
            spawnPosition,
            Quaternion.identity
        );

        EnemyMovement movement = enemy.GetComponent<EnemyMovement>();

        if (movement != null)
        {
            movement.player = player;
            movement.pathfinder = pathfinder;
        }

        EnemyAttack attack = enemy.GetComponent<EnemyAttack>();

        if (attack != null)
        {
            attack.player = player;
        }

        EnemyRangedAI rangedAI =
            enemy.GetComponent<EnemyRangedAI>();

        if (rangedAI != null)
        {
            rangedAI.player = player;
            rangedAI.pathfinder = pathfinder;
        }

        EnemyRangedAttack rangedAttack =
            enemy.GetComponent<EnemyRangedAttack>();

        if (rangedAttack != null)
        {
            rangedAttack.player = player;
            rangedAttack.bulletPrefab = rangedBulletPrefab;
        }

        // 精英敌人 AI 引用
        EliteEnemyAI eliteAI =
            enemy.GetComponent<EliteEnemyAI>();

        if (eliteAI != null)
        {
            eliteAI.player = player;
            eliteAI.movement = movement;
            eliteAI.meleeAttack = attack;
        }

        // 精英敌人扇形攻击引用
        EliteFanAttack eliteFanAttack =
            enemy.GetComponent<EliteFanAttack>();

        if (eliteFanAttack != null)
        {
            eliteFanAttack.player = player;
            eliteFanAttack.bulletPrefab = rangedBulletPrefab;
        }

        // 只有真正生成精英 Prefab 后才标记
        if (selectedPrefab == eliteEnemyPrefab)
        {
            hasSpawnedEliteThisWave = true;
            Debug.Log("精英敌人已生成！");
        }

        spawnedEnemies.Add(enemy);

        // 精英与普通敌人共用同一个生成事件，计数方式不变
        OnEnemySpawned?.Invoke();

        return true;
    }

    private bool IsSpawnPositionSafe(Vector3 position)
    {
        Vector3 bottom = position +
            Vector3.up * checkBottom;

        Vector3 top = position +
            Vector3.up * checkTop;

        bool hasOverlap = Physics.CheckCapsule(
            bottom,
            top,
            checkRadius,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        return !hasOverlap;
    }

    public void ClearEnemies()
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }

        foreach (GameObject enemy in spawnedEnemies)
        {
            if (enemy != null)
            {
                Destroy(enemy);
            }
        }

        spawnedEnemies.Clear();
        availablePositions.Clear();

        hasSpawned = false;
        isSpawning = false;

        shouldSpawnEliteThisWave = false;
        hasSpawnedEliteThisWave = false;
    }

    [ContextMenu("测试生成敌人")]
    private void TestSpawnEnemies()
    {
        SpawnEnemies();
    }

    [ContextMenu("测试分批生成")]
    private void TestBatchSpawnEnemies()
    {
        StartBatchSpawning(
            spawnCount,
            batchSize,
            batchInterval
        );
    }
}
