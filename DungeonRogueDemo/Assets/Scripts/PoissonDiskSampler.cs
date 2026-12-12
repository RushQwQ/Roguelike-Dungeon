
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PoissonDiskSampler : MonoBehaviour
{
    [Header("引用")]
    public DungeonConnectivity dungeonConnectivity;
    public DungeonPointGenerator pointGenerator;

    [Header("采样参数")]
    public float minDistance = 4f;
    public int attemptsPerPoint = 30;

    [Header("安全区域")]
    public float spawnProtectionRadius = 8f;
    public float exitProtectionRadius = 5f;

    [Header("测试显示")]
    public bool showDebugMarkers = true;
    public float markerSize = 0.5f;

    // 最终采样得到的世界坐标
    public List<Vector3> samplePositions = new List<Vector3>();

    // 测试标记物体
    private List<GameObject> markers = new List<GameObject>();

    private float gridCellSize;
    private Vector2 areaMin;
    private Vector2 areaMax;

    private int gridWidth;
    private int gridHeight;

    private int[,] accelerationGrid;

    IEnumerator Start()
    {
        // 等待地图修复和出生点、出口生成完成
        while (dungeonConnectivity == null ||
               !dungeonConnectivity.IsRepaired ||
               pointGenerator == null ||
               !pointGenerator.IsGenerated)
        {
            yield return null;
        }

        GenerateSamples();
    }

    public void GenerateSamples()
    {
        if (minDistance <= 0f)
        {
            Debug.LogError("Min Distance 必须大于 0！");
            return;
        }

        CellType[,] map = dungeonConnectivity.dungeonGenerator.Map;

        int width = map.GetLength(0);
        int height = map.GetLength(1);

        float cellSize = dungeonConnectivity.dungeonGenerator.cellSize;

        // 地图在世界坐标中的边界
        areaMin = new Vector2(
            -width * cellSize / 2f,
            -height * cellSize / 2f
        );

        areaMax = new Vector2(
            width * cellSize / 2f,
            height * cellSize / 2f
        );

        // 加速网格的单元格尺寸
        gridCellSize = minDistance / Mathf.Sqrt(2f);

        gridWidth = Mathf.CeilToInt(
            (areaMax.x - areaMin.x) / gridCellSize
        );

        gridHeight = Mathf.CeilToInt(
            (areaMax.y - areaMin.y) / gridCellSize
        );

        accelerationGrid = new int[gridWidth, gridHeight];

        // -1 表示该位置没有采样点
        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z < gridHeight; z++)
            {
                accelerationGrid[x, z] = -1;
            }
        }

        samplePositions.Clear();
        ClearMarkers();

        List<Vector2> points = new List<Vector2>();
        List<int> activeList = new List<int>();

        // 随机寻找第一个有效采样点
        bool foundInitialPoint = false;

        for (int i = 0; i < 1000; i++)
        {
            Vector2 candidate = new Vector2(
                Random.Range(areaMin.x, areaMax.x),
                Random.Range(areaMin.y, areaMax.y)
            );

            if (IsValidCandidate(candidate, points, map, cellSize))
            {
                AddPoint(candidate, points, activeList);
                foundInitialPoint = true;
                break;
            }
        }

        if (!foundInitialPoint)
        {
            Debug.LogError("无法找到有效的初始采样点！");
            return;
        }

        // Bridson 泊松圆盘采样
        while (activeList.Count > 0)
        {
            int randomIndex = Random.Range(0, activeList.Count);
            int pointIndex = activeList[randomIndex];

            Vector2 center = points[pointIndex];

            bool foundCandidate = false;

            for (int attempt = 0; attempt < attemptsPerPoint; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);

                // 候选点距离当前点在 minDistance 到 2*minDistance 之间
                float distance = Random.Range(
                    minDistance,
                    minDistance * 2f
                );

                Vector2 candidate = center + new Vector2(
                    Mathf.Cos(angle) * distance,
                    Mathf.Sin(angle) * distance
                );

                if (IsValidCandidate(candidate, points, map, cellSize))
                {
                    AddPoint(candidate, points, activeList);
                    foundCandidate = true;
                    break;
                }
            }

            // 尝试多次仍然找不到新点，则移出活动列表
            if (!foundCandidate)
            {
                activeList.RemoveAt(randomIndex);
            }
        }

        // 转换为 Unity 世界坐标
        foreach (Vector2 point in points)
        {
            samplePositions.Add(
                new Vector3(point.x, 0.5f, point.y)
            );
        }

        Debug.Log("========== 泊松圆盘采样结果 ==========");
        Debug.Log("采样点数量：" + samplePositions.Count);
        Debug.Log("最小点间距：" + minDistance);
        Debug.Log("====================================");

        if (showDebugMarkers)
        {
            ShowMarkers();
        }
    }

    private void AddPoint(
        Vector2 point,
        List<Vector2> points,
        List<int> activeList)
    {
        int index = points.Count;

        points.Add(point);
        activeList.Add(index);

        Vector2Int gridPosition = GetGridPosition(point);

        accelerationGrid[gridPosition.x, gridPosition.y] = index;
    }

    private bool IsValidCandidate(
        Vector2 candidate,
        List<Vector2> points,
        CellType[,] map,
        float cellSize)
    {
        // 地图边界检查
        if (candidate.x < areaMin.x ||
            candidate.x >= areaMax.x ||
            candidate.y < areaMin.y ||
            candidate.y >= areaMax.y)
        {
            return false;
        }

        // 检查对应地图格子是否为地面
        int mapX = Mathf.FloorToInt(
            (candidate.x - areaMin.x) / cellSize
        );

        int mapZ = Mathf.FloorToInt(
            (candidate.y - areaMin.y) / cellSize
        );

        if (mapX < 0 || mapX >= map.GetLength(0) ||
            mapZ < 0 || mapZ >= map.GetLength(1))
        {
            return false;
        }

        if (map[mapX, mapZ] != CellType.Floor)
        {
            return false;
        }

        // 玩家出生点和出口安全距离检查
        Vector2 playerPosition = GridToWorld(
            pointGenerator.playerSpawnPoint,
            cellSize
        );

        Vector2 exitPosition = GridToWorld(
            pointGenerator.exitPoint,
            cellSize
        );

        if (Vector2.Distance(candidate, playerPosition)
            < spawnProtectionRadius)
        {
            return false;
        }

        if (Vector2.Distance(candidate, exitPosition)
            < exitProtectionRadius)
        {
            return false;
        }

        // 检查周围网格中的采样点
        Vector2Int gridPosition = GetGridPosition(candidate);

        int searchRange = 2;

        for (int x = -searchRange; x <= searchRange; x++)
        {
            for (int z = -searchRange; z <= searchRange; z++)
            {
                int checkX = gridPosition.x + x;
                int checkZ = gridPosition.y + z;

                if (checkX < 0 || checkX >= gridWidth ||
                    checkZ < 0 || checkZ >= gridHeight)
                {
                    continue;
                }

                int existingIndex =
                    accelerationGrid[checkX, checkZ];

                if (existingIndex == -1)
                {
                    continue;
                }

                Vector2 existingPoint = points[existingIndex];

                if (Vector2.Distance(candidate, existingPoint)
                    < minDistance)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private Vector2Int GetGridPosition(Vector2 point)
    {
        int x = Mathf.FloorToInt(
            (point.x - areaMin.x) / gridCellSize
        );

        int z = Mathf.FloorToInt(
            (point.y - areaMin.y) / gridCellSize
        );

        return new Vector2Int(x, z);
    }

    private Vector2 GridToWorld(
        Vector2Int gridPosition,
        float cellSize)
    {
        float width = dungeonConnectivity.dungeonGenerator.width;
        float height = dungeonConnectivity.dungeonGenerator.height;

        float worldX =
            (gridPosition.x - width / 2f + 0.5f) * cellSize;

        float worldZ =
            (gridPosition.y - height / 2f + 0.5f) * cellSize;

        return new Vector2(worldX, worldZ);
    }

    private void ShowMarkers()
    {
        ClearMarkers();

        foreach (Vector3 position in samplePositions)
        {
            GameObject marker = GameObject.CreatePrimitive(
                PrimitiveType.Sphere
            );

            marker.name = "PoissonSamplePoint";
            marker.transform.position = position;
            marker.transform.localScale =
                Vector3.one * markerSize;

            // 测试标记不需要物理碰撞
            Collider markerCollider =
                marker.GetComponent<Collider>();

            if (markerCollider != null)
            {
                Destroy(markerCollider);
            }

            marker.transform.SetParent(transform);

            markers.Add(marker);
        }
    }

    private void ClearMarkers()
    {
        foreach (GameObject marker in markers)
        {
            if (marker != null)
            {
                Destroy(marker);
            }
        }

        markers.Clear();
    }

    // 为新生成的地牢重新生成泊松圆盘采样点
    public void RegenerateSamples()
    {
        Debug.Log("========== 开始重新生成采样点 ==========");

        // 检查连通性修复是否完成
        if (dungeonConnectivity == null || !dungeonConnectivity.IsRepaired)
        {
            Debug.LogError("地图尚未完成连通性修复，无法生成采样点！");
            return;
        }

        // 检查玩家出生点和出口是否已经生成
        if (pointGenerator == null || !pointGenerator.IsGenerated)
        {
            Debug.LogError("玩家出生点或出口尚未生成，无法生成采样点！");
            return;
        }

        // 重新执行采样
        GenerateSamples();

        Debug.Log("新地牢的泊松圆盘采样点重新生成完成！");
    }
}
