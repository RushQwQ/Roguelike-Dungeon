
using UnityEngine;

[RequireComponent(typeof(EnemyMovement))]
[RequireComponent(typeof(EnemyAttack))]
public class EnemyAI : MonoBehaviour
{
    public enum EnemyState
    {
        Patrol,
        Detect,
        Chase,
        Attack
    }

    [Header("当前状态")]
    public EnemyState currentState = EnemyState.Patrol;

    [Header("玩家与组件")]
    public Transform player;
    public EnemyMovement movement;
    public EnemyAttack enemyAttack;
    public AStarPathfinder pathfinder;
    public DungeonGenerator dungeonGenerator;

    [Header("视野设置")]
    public float visionRange = 10f;
    [Range(0f, 360f)]
    public float visionAngle = 120f;
    public float eyeHeight = 1f;
    public float detectionDuration = 0.4f;

    [Header("追击设置")]
    public float loseTargetTime = 4f;
    public float attackRange = 1.5f;

    [Header("巡逻设置")]
    public float patrolRadius = 8f;
    public float patrolWaitTime = 2f;
    public float patrolStoppingDistance = 0.5f;

    private Vector3 patrolCenter;
    private float stateTimer;
    private float lastSeenTime;
    private float patrolWaitTimer;

    private bool hasPatrolTarget = false;

    private void Start()
    {
        if (movement == null)
            movement = GetComponent<EnemyMovement>();

        if (enemyAttack == null)
            enemyAttack = GetComponent<EnemyAttack>();

        // EnemySpawner 在实例化后会给 EnemyMovement 注入引用
        if (movement != null)
        {
            if (player == null)
                player = movement.player;

            if (pathfinder == null)
                pathfinder = movement.pathfinder;
        }

        if (pathfinder != null)
            dungeonGenerator = pathfinder.dungeonGenerator;

        if (enemyAttack != null)
        {
            if (player == null)
                player = enemyAttack.player;

            enemyAttack.attackRange = attackRange;
        }

        patrolCenter = transform.position;

        if (player == null || movement == null ||
            enemyAttack == null || pathfinder == null ||
            dungeonGenerator == null)
        {
            Debug.LogError(
                "EnemyAI：缺少必要引用，请检查 EnemySpawner 和 Prefab！",
                this
            );

            enabled = false;
            return;
        }

        EnterPatrol();
    }

    private void Update()
    {
        if (player == null)
            return;

        switch (currentState)
        {
            case EnemyState.Patrol:
                UpdatePatrol();
                break;

            case EnemyState.Detect:
                UpdateDetect();
                break;

            case EnemyState.Chase:
                UpdateChase();
                break;

            case EnemyState.Attack:
                UpdateAttack();
                break;
        }
    }

    // =========================
    // 巡逻状态
    // =========================

    private void EnterPatrol()
    {
        currentState = EnemyState.Patrol;

        movement.StopMoving();

        hasPatrolTarget = false;
        patrolWaitTimer = 0f;

        Debug.Log("敌人进入巡逻状态", this);
    }

    private void UpdatePatrol()
    {
        if (CanSeePlayer())
        {
            EnterDetect();
            return;
        }

        if (!hasPatrolTarget)
        {
            patrolWaitTimer += Time.deltaTime;

            if (patrolWaitTimer >= patrolWaitTime)
                ChoosePatrolTarget();

            return;
        }

        if (movement.IsAtDestination())
        {
            movement.StopMoving();
            hasPatrolTarget = false;
            patrolWaitTimer = 0f;
        }
    }

    private void ChoosePatrolTarget()
    {
        if (dungeonGenerator == null)
            return;

        CellType[,] map = dungeonGenerator.Map;

        if (map == null)
            return;

        for (int i = 0; i < 30; i++)
        {
            int x = Random.Range(0, dungeonGenerator.width);
            int z = Random.Range(0, dungeonGenerator.height);

            if (map[x, z] != CellType.Floor)
                continue;

            float cellSize = dungeonGenerator.cellSize;

            Vector3 target = new Vector3(
                (x - (dungeonGenerator.width - 1) * 0.5f) * cellSize,
                0f,
                (z - (dungeonGenerator.height - 1) * 0.5f) * cellSize
            );

            Vector3 offset = target - patrolCenter;
            offset.y = 0f;

            if (offset.magnitude > patrolRadius)
                continue;

            // 检查目标是否能通过 A* 到达
            var path = pathfinder.FindPath(
                transform.position,
                target
            );

            if (path == null || path.Count < 2)
                continue;

            movement.MoveTo(target, patrolStoppingDistance);
            hasPatrolTarget = true;
            return;
        }

        // 找不到合适的巡逻点时，稍后再试
        patrolWaitTimer = 0f;
    }

    // =========================
    // 发现状态
    // =========================

    private void EnterDetect()
    {
        currentState = EnemyState.Detect;

        movement.StopMoving();

        stateTimer = 0f;
        lastSeenTime = Time.time;

        Debug.Log("敌人发现玩家！", this);
    }

    private void UpdateDetect()
    {
        if (!CanSeePlayer())
        {
            EnterPatrol();
            return;
        }

        stateTimer += Time.deltaTime;

        if (stateTimer >= detectionDuration)
        {
            EnterChase();
        }
    }

    // =========================
    // 追击状态
    // =========================

    private void EnterChase()
    {
        currentState = EnemyState.Chase;

        lastSeenTime = Time.time;

        Debug.Log("敌人开始追击玩家！", this);
    }

    private void UpdateChase()
    {
        float distance = GetPlayerDistance();

        if (distance <= attackRange)
        {
            EnterAttack();
            return;
        }

        if (CanSeePlayer())
        {
            lastSeenTime = Time.time;
        }
        else if (Time.time - lastSeenTime >= loseTargetTime)
        {
            EnterPatrol();
            return;
        }

        // 持续更新目标位置，EnemyMovement 会按间隔重新寻路
        movement.MoveTo(player.position, attackRange * 0.8f);
    }

    // =========================
    // 攻击状态
    // =========================

    private void EnterAttack()
    {
        currentState = EnemyState.Attack;

        movement.StopMoving();

        Debug.Log("敌人进入攻击状态！", this);
    }

    private void UpdateAttack()
    {
        float distance = GetPlayerDistance();

        if (distance > attackRange)
        {
            EnterChase();
            return;
        }

        enemyAttack.TryAttack();
    }

    // =========================
    // 视野检测
    // =========================

    private bool CanSeePlayer()
    {
        if (player == null)
            return false;

        Vector3 eyePosition =
            transform.position + Vector3.up * eyeHeight;

        Vector3 targetPosition =
            player.position + Vector3.up * 1f;

        Vector3 direction =
            targetPosition - eyePosition;

        float distance = direction.magnitude;

        if (distance > visionRange)
            return false;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return true;

        float angle = Vector3.Angle(
            transform.forward,
            direction.normalized
        );

        if (angle > visionAngle * 0.5f)
            return false;

        // 检查玩家与敌人之间是否存在墙体遮挡
        Vector3 rayDirection =
            (targetPosition - eyePosition).normalized;

        RaycastHit hit;

        if (Physics.Raycast(
            eyePosition,
            rayDirection,
            out hit,
            distance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            Transform hitTransform = hit.transform;

            if (hitTransform == player ||
                hitTransform.IsChildOf(player))
            {
                return true;
            }

            return false;
        }

        return true;
    }

    private float GetPlayerDistance()
    {
        Vector3 direction =
            player.position - transform.position;

        direction.y = 0f;

        return direction.magnitude;
    }

    private void OnDrawGizmosSelected()
    {
        // 视野范围
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, visionRange);

        // 巡逻范围
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(patrolCenter, patrolRadius);
    }
}
