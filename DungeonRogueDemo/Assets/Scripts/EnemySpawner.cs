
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

    [Min(1)]
    public int maxAliveAtOnce = 12;
    [Min(0)] public int lateExtraAliveCap = 4;
    [Min(1)] public int wavesPerExtraAlive = 3;
    [Min(1)] public int unchangedThroughWave = 10;
    [Min(0f)] public float eliteWallClearance = 0.8f;
    private int currentAliveLimit;

    public int PlannedEliteCount { get; private set; }
    public float SpawnedHealthTotal { get; private set; }

    private int spawnedEliteCount;
    private float waveHealthMultiplier = 1f;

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
    public IReadOnlyList<GameObject> SpawnedEnemies => spawnedEnemies;
    public bool HasSpawned => hasSpawned;
    public bool IsSpawning => isSpawning;

    void Start()
    {
        if (spawnOnStart)
        {
            SpawnEnemies();
        }
    }

    public void ConfigureEliteSpawnForWave(int wave, float healthMultiplier)
    {
        int extra = Mathf.Max(0, wave - unchangedThroughWave);
        currentAliveLimit = Mathf.Max(1, maxAliveAtOnce) +
            Mathf.Min(lateExtraAliveCap, extra / Mathf.Max(1, wavesPerExtraAlive));
        waveHealthMultiplier = Mathf.Max(0f, healthMultiplier);
        PlannedEliteCount = 0;
        spawnedEliteCount = 0;
        SpawnedHealthTotal = 0f;

        if (eliteEnemyPrefab == null || wave < 4)
        {
            eliteSpawnChance = 0f;
            return;
        }

        eliteSpawnChance = 0.75f / (1f + Mathf.Exp(-(wave - 4f) / 1.2f));
        int eliteLimit = wave >= 8 ? 2 : 1;
        for (int i = 0; i < eliteLimit; i++)
        {
            if (UnityEngine.Random.value < eliteSpawnChance)
                PlannedEliteCount++;
        }
    }

    public float EstimateWaveSupplyHp(int totalEnemyCount)
    {
        float regularHp = GetPrefabEnemyHp(enemyPrefab);
        float eliteHp = GetPrefabEnemyHp(eliteEnemyPrefab);
        int eliteCount = Mathf.Min(PlannedEliteCount, totalEnemyCount);
        return ((totalEnemyCount - eliteCount) * regularHp + eliteCount * eliteHp) * waveHealthMultiplier;
    }

    private float GetPrefabEnemyHp(GameObject prefab)
    {
        if (prefab == null) return 0f;
        EnemyHealth health = prefab.GetComponent<EnemyHealth>();
        return health != null ? health.maxHealth : 0f;
    }

    private int GetAliveSpawnedEnemyCount()
    {
        int alive = 0;
        foreach (GameObject enemy in spawnedEnemies)
        {
            if (enemy != null) alive++;
        }
        return alive;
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
                while (GetAliveSpawnedEnemyCount() >= Mathf.Max(1, currentAliveLimit > 0 ? currentAliveLimit : maxAliveAtOnce))
                    yield return null;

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

        Vector3 spawnPosition = availablePositions[randomIndex];
        availablePositions.RemoveAt(randomIndex);

        GameObject selectedPrefab = enemyPrefab;
        bool spawnElite = spawnedEliteCount < PlannedEliteCount && eliteEnemyPrefab != null;
        if (spawnElite)
        {
            selectedPrefab = eliteEnemyPrefab;
        }
        else if (rangedEnemyPrefab != null &&
                 UnityEngine.Random.value < rangedEnemySpawnChance)
        {
            selectedPrefab = rangedEnemyPrefab;
        }

        float normalBottomOffset = GetPrefabCapsuleBottomOffset(enemyPrefab);
        float selectedBottomOffset = GetPrefabCapsuleBottomOffset(selectedPrefab);
        float groundY = spawnHeight + normalBottomOffset;
        spawnPosition.y = groundY - selectedBottomOffset;

        if (!IsSpawnPositionSafe(spawnPosition, groundY, selectedPrefab))
            return false;

        // 为精英保留额外的墙边空间，避免生成在墙角。
        if (spawnElite && Physics.CheckCapsule(
            new Vector3(spawnPosition.x, groundY + 1.05f, spawnPosition.z),
            new Vector3(spawnPosition.x, groundY + 1.4f, spawnPosition.z),
            Mathf.Min(1f, Mathf.Max(0.05f, eliteWallClearance)),
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return false;

        if (spawnElite)
            spawnedEliteCount++;

        GameObject enemy = Instantiate(
            selectedPrefab,
            spawnPosition,
            Quaternion.identity
        );

        EnemyHealth spawnedHealth = enemy.GetComponent<EnemyHealth>();
        if (spawnedHealth != null)
        {
            spawnedHealth.maxHealth *= waveHealthMultiplier;
            SpawnedHealthTotal += spawnedHealth.maxHealth;
        }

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

        spawnedEnemies.Add(enemy);

        // 精英与普通敌人共用同一个生成事件，计数方式不变
        OnEnemySpawned?.Invoke();

        return true;
    }

    private float GetPrefabCapsuleBottomOffset(GameObject prefab)
    {
        if (prefab == null)
            return -1f;

        CapsuleCollider capsule = prefab.GetComponent<CapsuleCollider>();
        if (capsule == null || capsule.direction != 1)
            return -1f;

        float verticalScale = Mathf.Abs(prefab.transform.lossyScale.y);
        return (capsule.center.y - capsule.height * 0.5f) * verticalScale;
    }

    private bool IsSpawnPositionSafe(Vector3 rootPosition, float groundY, GameObject prefab)
    {
        CapsuleCollider capsule = prefab != null ? prefab.GetComponent<CapsuleCollider>() : null;
        if (capsule == null || capsule.direction != 1)
        {
            Vector3 bottom = rootPosition + Vector3.up * checkBottom;
            Vector3 top = rootPosition + Vector3.up * checkTop;
            return !Physics.CheckCapsule(
                bottom,
                top,
                checkRadius,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
        }

        Vector3 scale = prefab.transform.lossyScale;
        float verticalScale = Mathf.Abs(scale.y);
        float horizontalScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float height = capsule.height * verticalScale;
        float radius = Mathf.Min(capsule.radius * horizontalScale, checkRadius * horizontalScale);
        radius = Mathf.Max(0.05f, radius);

        Vector3 bottomCenter = new Vector3(rootPosition.x, groundY + radius + 0.05f, rootPosition.z);
        Vector3 topCenter = new Vector3(rootPosition.x, groundY + height - radius - 0.05f, rootPosition.z);
        if (topCenter.y < bottomCenter.y)
            topCenter = bottomCenter;

        return !Physics.CheckCapsule(
            bottomCenter,
            topCenter,
            radius,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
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

        PlannedEliteCount = 0;
        spawnedEliteCount = 0;
        SpawnedHealthTotal = 0f;
        waveHealthMultiplier = 1f;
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
