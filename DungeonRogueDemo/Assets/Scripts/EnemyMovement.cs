
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemyMovement : MonoBehaviour
{
    [Header("玩家引用")]
    public Transform player;

    [Header("寻路引用")]
    public AStarPathfinder pathfinder;

    [Header("移动设置")]
    public float moveSpeed = 5.5f;
    public float stopDistance = 1.2f;

    [Header("寻路设置")]
    public float repathInterval = 0.5f;
    public float waypointReachDistance = 0.35f;

    private Rigidbody rb;

    private List<Vector3> currentPath = new List<Vector3>();
    private int currentWaypointIndex = 0;

    private Vector3 destination;
    private float destinationStopDistance;

    private float nextRepathTime = 0f;
    private bool hasDestination = false;

    public bool HasDestination => hasDestination;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (!hasDestination || pathfinder == null)
            return;

        if (Time.time >= nextRepathTime)
        {
            CalculatePath();
            nextRepathTime = Time.time + repathInterval;
        }
    }

    private void FixedUpdate()
    {
        if (!hasDestination || pathfinder == null)
        {
            StopVelocity();
            return;
        }

        Vector3 destinationDirection = destination - rb.position;
        destinationDirection.y = 0f;

        if (destinationDirection.magnitude <= destinationStopDistance)
        {
            StopVelocity();
            return;
        }

        if (currentPath == null ||
            currentPath.Count == 0 ||
            currentWaypointIndex >= currentPath.Count)
        {
            StopVelocity();
            return;
        }

        Vector3 targetPosition = currentPath[currentWaypointIndex];
        Vector3 direction = targetPosition - rb.position;
        direction.y = 0f;

        if (direction.magnitude <= waypointReachDistance)
        {
            currentWaypointIndex++;

            if (currentWaypointIndex >= currentPath.Count)
            {
                StopVelocity();
                return;
            }

            targetPosition = currentPath[currentWaypointIndex];
            direction = targetPosition - rb.position;
            direction.y = 0f;
        }

        if (direction.sqrMagnitude < 0.001f)
        {
            StopVelocity();
            return;
        }

        Vector3 moveVelocity = direction.normalized * moveSpeed;

        rb.linearVelocity = new Vector3(
            moveVelocity.x,
            rb.linearVelocity.y,
            moveVelocity.z
        );

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        rb.MoveRotation(targetRotation);
    }

    // 移动到指定位置
    public void MoveTo(Vector3 target, float stoppingDistance = 0.5f)
    {
        destination = target;
        destinationStopDistance = stoppingDistance;
        hasDestination = true;
    }

    // 停止移动并清除目标
    public void StopMoving()
    {
        hasDestination = false;
        currentPath.Clear();
        currentWaypointIndex = 0;
        StopVelocity();
    }

    // 判断是否到达指定位置
    public bool IsAtDestination()
    {
        if (!hasDestination)
            return true;

        Vector3 direction = destination - rb.position;
        direction.y = 0f;

        return direction.magnitude <= destinationStopDistance + 0.15f;
    }

    // 计算 A* 路径
    private void CalculatePath()
    {
        if (pathfinder == null || !hasDestination)
            return;

        currentPath = pathfinder.FindPath(
            rb.position,
            destination
        );

        currentWaypointIndex = currentPath.Count > 1 ? 1 : 0;
    }

    private void StopVelocity()
    {
        if (rb == null)
            return;

        rb.linearVelocity = new Vector3(
            0f,
            rb.linearVelocity.y,
            0f
        );
    }
}
