
using UnityEngine;

[RequireComponent(typeof(EnemyMovement))]
[RequireComponent(typeof(EnemyRangedAttack))]
public class EnemyRangedAI : MonoBehaviour
{
    public enum EnemyState
    {
        Patrol,
        Detect,
        Chase,
        Attack
    }

    [Header("组件引用")]
    public Transform player;
    public EnemyMovement movement;
    public EnemyRangedAttack rangedAttack;
    public AStarPathfinder pathfinder;
    public DungeonGenerator dungeonGenerator;

    [Header("视野设置")]
    public float visionRange = 12f;
    [Range(0f, 360f)]
    public float visionAngle = 120f;
    public float eyeHeight = 1f;
    public float detectionDuration = 0.4f;

    [Header("追击设置")]
    public float loseTargetTime = 4f;
    public float attackRange = 8f;
    public float preferredDistance = 6f;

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

        if (rangedAttack == null)
            rangedAttack = GetComponent<EnemyRangedAttack>();

        if (movement != null)
        {
            if (player == null)
                player = movement.player;

            if (pathfinder == null)
                pathfinder = movement.pathfinder;
        }

        if (pathfinder != null)
            dungeonGenerator = pathfinder.dungeonGenerator;

        if (rangedAttack != null)
        {
            if (player == null)
                player = rangedAttack.player;

            rangedAttack.attackRange = attackRange;
        }

        patrolCenter = transform.position;

        if (player == null || movement == null ||
            rangedAttack == null || pathfinder == null ||
            dungeonGenerator == null)
        {
            Debug.LogError(
                "EnemyRangedAI：缺少必要引用，请检查 EnemySpawner 和 Prefab！",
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

    public EnemyState currentState = EnemyState.Patrol;

    private void EnterPatrol()
    {
        currentState = EnemyState.Patrol;
        movement.StopMoving();
        hasPatrolTarget = false;
        patrolWaitTimer = 0f;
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

            var path = pathfinder.FindPath(transform.position, target);

            if (path == null || path.Count < 2)
                continue;

            movement.MoveTo(target, patrolStoppingDistance);
            hasPatrolTarget = true;
            return;
        }

        patrolWaitTimer = 0f;
    }

    private void EnterDetect()
    {
        currentState = EnemyState.Detect;
        movement.StopMoving();
        stateTimer = 0f;
        lastSeenTime = Time.time;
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
            EnterChase();
    }

    private void EnterChase()
    {
        currentState = EnemyState.Chase;
        lastSeenTime = Time.time;
    }

    private void UpdateChase()
    {
        float distance = GetPlayerDistance();

        if (distance <= attackRange && CanSeePlayer())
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

        movement.MoveTo(player.position, preferredDistance);
    }

    private void EnterAttack()
    {
        currentState = EnemyState.Attack;
        movement.StopMoving();
    }

    private void UpdateAttack()
    {
        float distance = GetPlayerDistance();

        if (!CanSeePlayer())
        {
            if (Time.time - lastSeenTime >= loseTargetTime)
                EnterPatrol();
            else
                EnterChase();

            return;
        }

        lastSeenTime = Time.time;

        if (distance > attackRange)
        {
            EnterChase();
            return;
        }

        // 面向玩家
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }

        // 太近时后退，保持射击距离
        if (distance < preferredDistance - 1f)
        {
            Vector3 retreatPosition =
                transform.position - direction.normalized * 3f;

            movement.MoveTo(retreatPosition, 0.5f);
        }
        else
        {
            movement.StopMoving();
        }

        rangedAttack.TryAttack();
    }

    private bool CanSeePlayer()
    {
        Vector3 eyePosition =
            transform.position + Vector3.up * eyeHeight;

        Vector3 targetPosition =
            player.position + Vector3.up;

        Vector3 direction = targetPosition - eyePosition;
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

        Vector3 rayDirection =
            (targetPosition - eyePosition).normalized;

        if (Physics.Raycast(
            eyePosition,
            rayDirection,
            out RaycastHit hit,
            distance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            Transform hitTransform = hit.transform;

            return hitTransform == player ||
                   hitTransform.IsChildOf(player);
        }

        return true;
    }

    private float GetPlayerDistance()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        return direction.magnitude;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, visionRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(patrolCenter, patrolRadius);
    }
}
