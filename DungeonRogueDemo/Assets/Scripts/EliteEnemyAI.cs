
using UnityEngine;

[RequireComponent(typeof(EnemyMovement))]
[RequireComponent(typeof(EnemyAttack))]
[RequireComponent(typeof(EliteFanAttack))]
public class EliteEnemyAI : MonoBehaviour
{
    public enum EliteState
    {
        Patrol,
        Detect,
        Combat
    }

    [Header("组件引用")]
    public Transform player;
    public EnemyMovement movement;
    public EnemyAttack meleeAttack;
    public EliteFanAttack fanAttack;
    public DungeonGenerator dungeonGenerator;

    [Header("视野设置")]
    public float visionRange = 12f;
    [Range(0f, 360f)]
    public float visionAngle = 120f;
    public float eyeHeight = 1f;
    public float detectionDuration = 0.4f;
    public float loseTargetTime = 4f;

    [Header("战斗设置")]
    public float meleeTriggerDistance = 2f;

    [Header("巡逻设置")]
    public float patrolRadius = 8f;
    public float patrolWaitTime = 2f;
    public float patrolStoppingDistance = 0.5f;

    private EliteState currentState = EliteState.Patrol;

    private float detectionTimer = 0f;
    private float loseTargetTimer = 0f;
    private float patrolWaitTimer = 0f;

    private bool hasPatrolTarget = false;

    private void Start()
    {
        if (movement == null)
            movement = GetComponent<EnemyMovement>();

        if (meleeAttack == null)
            meleeAttack = GetComponent<EnemyAttack>();

        if (fanAttack == null)
            fanAttack = GetComponent<EliteFanAttack>();

        if (movement != null && player == null)
            player = movement.player;

        if (dungeonGenerator == null)
            dungeonGenerator = FindFirstObjectByType<DungeonGenerator>();

        if (movement != null && player != null)
            movement.player = player;

        if (meleeAttack != null)
            meleeAttack.player = player;

        if (fanAttack != null)
            fanAttack.player = player;

        ChoosePatrolTarget();
    }

    private void Update()
    {
        if (player == null || movement == null)
            return;

        switch (currentState)
        {
            case EliteState.Patrol:
                UpdatePatrol();
                break;

            case EliteState.Detect:
                UpdateDetect();
                break;

            case EliteState.Combat:
                UpdateCombat();
                break;
        }
    }

    private void UpdatePatrol()
    {
        if (CanSeePlayer())
        {
            detectionTimer += Time.deltaTime;

            if (detectionTimer >= detectionDuration)
            {
                EnterCombat();
                return;
            }
        }
        else
        {
            detectionTimer = 0f;
        }

        if (movement.IsAtDestination())
        {
            if (hasPatrolTarget)
            {
                hasPatrolTarget = false;
                patrolWaitTimer = patrolWaitTime;
            }

            if (!hasPatrolTarget)
            {
                patrolWaitTimer -= Time.deltaTime;

                if (patrolWaitTimer <= 0f)
                    ChoosePatrolTarget();
            }
        }
    }

    private void UpdateDetect()
    {
        if (CanSeePlayer())
        {
            detectionTimer += Time.deltaTime;

            if (detectionTimer >= detectionDuration)
                EnterCombat();
        }
        else
        {
            detectionTimer = 0f;
            currentState = EliteState.Patrol;
            ChoosePatrolTarget();
        }
    }

    private void UpdateCombat()
    {
        if (fanAttack != null && fanAttack.IsAttacking)
        {
            movement.StopMoving();
            return;
        }

        if (CanSeePlayer())
        {
            loseTargetTimer = 0f;

            Vector3 direction = player.position - transform.position;
            direction.y = 0f;

            float distance = direction.magnitude;

            if (distance <= meleeTriggerDistance)
            {
                movement.StopMoving();

                if (meleeAttack != null)
                    meleeAttack.TryAttack();
            }
            else
            {
                if (fanAttack != null && fanAttack.CanAttack())
                {
                    movement.StopMoving();
                    fanAttack.TryStartAttack();
                }
                else
                {
                    movement.MoveTo(player.position, meleeTriggerDistance);
                }
            }
        }
        else
        {
            loseTargetTimer += Time.deltaTime;

            if (loseTargetTimer >= loseTargetTime)
            {
                currentState = EliteState.Patrol;
                loseTargetTimer = 0f;
                detectionTimer = 0f;
                ChoosePatrolTarget();
            }
            else
            {
                // 暂时失去视野时，继续向玩家最后所在位置移动
                movement.MoveTo(player.position, meleeTriggerDistance);
            }
        }
    }

    private void EnterCombat()
    {
        currentState = EliteState.Combat;
        detectionTimer = 0f;
        loseTargetTimer = 0f;

        Debug.Log("精英敌人发现玩家，进入战斗状态！", this);
    }

    private bool CanSeePlayer()
    {
        Vector3 eyePosition = transform.position
            + Vector3.up * eyeHeight;

        Vector3 targetPosition = player.position
            + Vector3.up * 0.8f;

        Vector3 direction = targetPosition - eyePosition;
        float distance = direction.magnitude;

        if (distance > visionRange)
            return false;

        Vector3 horizontalDirection = direction;
        horizontalDirection.y = 0f;

        if (horizontalDirection.sqrMagnitude < 0.001f)
            return true;

        float angle = Vector3.Angle(
            transform.forward,
            horizontalDirection.normalized
        );

        if (angle > visionAngle * 0.5f)
            return false;

        RaycastHit[] hits = Physics.RaycastAll(
            eyePosition,
            direction.normalized,
            distance
        );

        System.Array.Sort(hits, (a, b) =>
            a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform ||
                hit.transform.IsChildOf(transform))
                continue;

            // 忽略其他敌人的碰撞体
            if (hit.collider.GetComponentInParent<EnemyHealth>() != null)
                continue;

            // 玩家之前的碰撞体没有被墙壁挡住
            if (hit.transform == player ||
                hit.transform.IsChildOf(player))
                return true;

            // 其他碰撞体（例如墙壁）会阻挡视线
            return false;
        }

        return false;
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
            int x = UnityEngine.Random.Range(1, dungeonGenerator.width - 1);
            int z = UnityEngine.Random.Range(1, dungeonGenerator.height - 1);

            if (map[x, z] != CellType.Floor)
                continue;

            float cellSize = dungeonGenerator.cellSize;

            Vector3 target = new Vector3(
                (x - dungeonGenerator.width / 2) * cellSize,
                transform.position.y,
                (z - dungeonGenerator.height / 2) * cellSize
            );

            if (Vector3.Distance(transform.position, target) > patrolRadius)
                continue;

            movement.MoveTo(target, patrolStoppingDistance);
            hasPatrolTarget = true;
            patrolWaitTimer = patrolWaitTime;
            return;
        }

        // 找不到合适的巡逻点时，稍后再尝试
        patrolWaitTimer = patrolWaitTime;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, visionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeTriggerDistance);
    }
}
