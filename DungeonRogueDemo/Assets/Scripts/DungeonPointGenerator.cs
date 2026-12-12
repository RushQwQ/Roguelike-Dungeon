
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DungeonPointGenerator : MonoBehaviour
{
    [Header("引用")]
    public DungeonConnectivity dungeonConnectivity;
    public Transform player;
    public GameObject exitPrefab;

    [Header("出生与出口高度")]
    public float playerSpawnHeight = 1f;
    public float exitHeight = 0.5f;

    [Header("生成位置")]
    public Vector2Int playerSpawnPoint;
    public Vector2Int exitPoint;

    private GameObject exitInstance;
    private Vector3 exitWorldPosition;
    private Rigidbody playerRigidbody;
    private PortalArrowIndicator arrowIndicator;

    // 供方向箭头读取的公开属性
    public Vector3 ExitWorldPosition => exitWorldPosition;
    public bool HasExit => exitInstance != null;

    public bool IsGenerated { get; private set; } = false;

    IEnumerator Start()
    {
        // 等待地图连通性修复完成
        while (dungeonConnectivity == null ||
               !dungeonConnectivity.IsRepaired)
        {
            yield return null;
        }
        // 获取玩家身上的传送门方向箭头
        if (player != null)
        {
            arrowIndicator = player.GetComponent<PortalArrowIndicator>();
        }
        GeneratePoints();
    }

    public void GeneratePoints()
    {
        IsGenerated = false;

        if (dungeonConnectivity == null ||
            dungeonConnectivity.largestRegion.Count == 0)
        {
            Debug.LogError("没有可用的最大连通区域！");
            return;
        }

        if (player == null)
        {
            Debug.LogError("请设置 Player 引用！");
            return;
        }

        if (exitPrefab == null)
        {
            Debug.LogError("请设置 Exit Prefab！");
            return;
        }

        // 获取玩家 Rigidbody
        playerRigidbody = player.GetComponent<Rigidbody>();

        if (playerRigidbody == null)
        {
            Debug.LogError("Player 上没有 Rigidbody！");
            return;
        }

        DungeonGenerator generator =
            dungeonConnectivity.dungeonGenerator;

        CellType[,] map = generator.Map;

        // 第一次 BFS：从任意地面开始，寻找最远点
        Vector2Int start = dungeonConnectivity.largestRegion[0];

        Vector2Int pointB = FindFarthestPoint(start, map);

        // 第二次 BFS：从 pointB 出发，寻找最远点
        Vector2Int pointC = FindFarthestPoint(pointB, map);

        playerSpawnPoint = pointB;
        exitPoint = pointC;

        // 转换为 Unity 世界坐标
        Vector3 playerPosition = GridToWorld(
            playerSpawnPoint,
            generator.width,
            generator.height,
            generator.cellSize
        );

        Vector3 exitPosition = GridToWorld(
            exitPoint,
            generator.width,
            generator.height,
            generator.cellSize
        );

        // 设置玩家出生位置
        Vector3 finalPlayerPosition = new Vector3(
            playerPosition.x,
            playerSpawnHeight,
            playerPosition.z
        );

        // 清除玩家原有物理速度
        playerRigidbody.linearVelocity = Vector3.zero;
        playerRigidbody.angularVelocity = Vector3.zero;

        // 通过 Rigidbody 设置世界位置
        playerRigidbody.position = finalPlayerPosition;

        // 同步物理系统
        Physics.SyncTransforms();

        // 清理旧出口
        if (exitInstance != null)
        {
            Destroy(exitInstance);
        }

        // 保存出口世界坐标，暂时不生成传送门
        exitWorldPosition = new Vector3(
            exitPosition.x,
            exitHeight,
            exitPosition.z
        );

        Debug.Log("========== 出生点与出口生成 ==========");
        Debug.Log("玩家出生格子：" + playerSpawnPoint);
        Debug.Log("出口格子：" + exitPoint);
        Debug.Log("玩家 Rigidbody 坐标：" + playerRigidbody.position);
        Debug.Log("玩家 Transform 坐标：" + player.position);
        Debug.Log("出口预定世界坐标：" + exitWorldPosition);
        Debug.Log("====================================");

        IsGenerated = true;

        Debug.Log("出生点和出口生成状态：完成");
    }

    // 在预定位置生成传送门

    public void SpawnExit()
    {
        if (!IsGenerated)
        {
            Debug.LogError("地牢点位尚未生成，无法生成传送门！");
            return;
        }

        if (exitPrefab == null)
        {
            Debug.LogError("Exit Prefab 未配置！");
            return;
        }

        if (exitInstance != null)
        {
            Debug.LogWarning("传送门已经存在，不重复生成！");
            return;
        }

        exitInstance = Instantiate(
            exitPrefab,
            exitWorldPosition,
            Quaternion.identity
        );
        // 传送门生成成功后，显示方向箭头
        if (arrowIndicator != null)
        {
            arrowIndicator.ShowArrow();
        }
        // 自动获取场景中的地图重生成管理器
        DungeonRegenerationManager manager =
            FindObjectOfType<DungeonRegenerationManager>();

        // 将管理器传给传送门
        PortalInteraction portalInteraction =
            exitInstance.GetComponent<PortalInteraction>();

        if (portalInteraction != null)
        {
            portalInteraction.regenerationManager = manager;
        }
        else
        {
            Debug.LogError("Exit Prefab 上没有 PortalInteraction 组件！");
        }

        if (manager == null)
        {
            Debug.LogError("场景中没有找到 DungeonRegenerationManager！");
        }

        Debug.Log("传送门生成完成！");
    }


    // 为新生成的地牢重新计算玩家出生点和出口位置
    public void RegeneratePoints()
    {
        Debug.Log("========== 开始重新生成地牢点位 ==========");

        // 重置生成状态
        IsGenerated = false;
        // 进入新地图时隐藏旧传送门方向箭头
        if (arrowIndicator != null)
        {
            arrowIndicator.HideArrow();
        }
        
        // 删除旧传送门
        if (exitInstance != null)
        {
            Destroy(exitInstance);
            exitInstance = null;
        }

        // 重新计算出生点和出口位置
        GeneratePoints();

        if (IsGenerated)
        {
            Debug.Log("新地牢的玩家出生点和出口位置生成完成！");
        }
        else
        {
            Debug.LogError("新地牢的点位生成失败！");
        }
    }

    private Vector2Int FindFarthestPoint(
        Vector2Int start,
        CellType[,] map)
    {
        int width = map.GetLength(0);
        int height = map.GetLength(1);

        int[,] distances = new int[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                distances[x, z] = -1;
            }
        }

        Queue<Vector2Int> queue = new Queue<Vector2Int>();

        queue.Enqueue(start);
        distances[start.x, start.y] = 0;

        Vector2Int farthestPoint = start;
        int maxDistance = 0;

        Vector2Int[] directions =
        {
            new Vector2Int(0, 1),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
            new Vector2Int(1, 0)
        };

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();

            int currentDistance =
                distances[current.x, current.y];

            if (currentDistance > maxDistance)
            {
                maxDistance = currentDistance;
                farthestPoint = current;
            }

            foreach (Vector2Int direction in directions)
            {
                int nextX = current.x + direction.x;
                int nextZ = current.y + direction.y;

                if (nextX < 0 || nextX >= width ||
                    nextZ < 0 || nextZ >= height)
                {
                    continue;
                }

                if (map[nextX, nextZ] == CellType.Wall ||
                    distances[nextX, nextZ] != -1)
                {
                    continue;
                }

                distances[nextX, nextZ] =
                    currentDistance + 1;

                queue.Enqueue(new Vector2Int(nextX, nextZ));
            }
        }

        return farthestPoint;
    }

    private Vector3 GridToWorld(
        Vector2Int gridPosition,
        int width,
        int height,
        float cellSize)
    {
        float worldX =
            (gridPosition.x - width / 2f + 0.5f) * cellSize;

        float worldZ =
            (gridPosition.y - height / 2f + 0.5f) * cellSize;

        return new Vector3(worldX, 0f, worldZ);
    }
}
