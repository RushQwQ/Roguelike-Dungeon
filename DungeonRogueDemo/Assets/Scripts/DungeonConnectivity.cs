
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DungeonConnectivity : MonoBehaviour
{
    public DungeonGenerator dungeonGenerator;
    public DungeonVisualizer dungeonVisualizer;

    // 所有连通区域
    private List<List<Vector2Int>> regions = new List<List<Vector2Int>>();

    // 最大连通区域
    public List<Vector2Int> largestRegion = new List<Vector2Int>();

    private readonly Vector2Int[] directions =
    {
        new Vector2Int(0, 1),
        new Vector2Int(0, -1),
        new Vector2Int(-1, 0),
        new Vector2Int(1, 0)
    };

    private bool hasAnalyzed = false;
    public bool IsRepaired { get; private set; } = false;

    // 实验统计数据
    public int RegionCount => regions.Count;

    public int TotalFloorCount { get; private set; }

    public bool IsInitiallyConnected =>
        RegionCount == 1 && TotalFloorCount > 0;

    IEnumerator Start()
    {
        while (dungeonGenerator == null ||
               dungeonGenerator.Map == null)
        {
            yield return null;
        }

        // 先检测，再修复
        AnalyzeConnectivity();
        RepairConnectivity();
    }

    public void AnalyzeConnectivity()
    {
        CellType[,] map = dungeonGenerator.Map;

        int width = dungeonGenerator.width;
        int height = dungeonGenerator.height;

        bool[,] visited = new bool[width, height];

        regions.Clear();
        largestRegion.Clear();

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                if (map[x, z] == CellType.Wall || visited[x, z])
                {
                    continue;
                }

                List<Vector2Int> region =
                    BFS(x, z, map, visited, width, height);

                regions.Add(region);

                if (region.Count > largestRegion.Count)
                {
                    largestRegion = region;
                }
            }
        }

        hasAnalyzed = true;

        TotalFloorCount = 0;

        Debug.Log("========== 修复前连通性检测 ==========");
        Debug.Log("连通区域数量：" + regions.Count);

        for (int i = 0; i < regions.Count; i++)
        {
            Debug.Log(
                "连通区域 " + (i + 1) +
                "：包含 " + regions[i].Count + " 个地面格子"
            );

            TotalFloorCount += regions[i].Count;
        }

        Debug.Log("修复前地面总数：" + TotalFloorCount);
        Debug.Log("最大连通区域数量：" + largestRegion.Count);
        Debug.Log("====================================");
    }

    private List<Vector2Int> BFS(
        int startX,
        int startZ,
        CellType[,] map,
        bool[,] visited,
        int width,
        int height)
    {
        List<Vector2Int> region = new List<Vector2Int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();

        Vector2Int start = new Vector2Int(startX, startZ);

        queue.Enqueue(start);
        visited[startX, startZ] = true;

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            region.Add(current);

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
                    visited[nextX, nextZ])
                {
                    continue;
                }

                visited[nextX, nextZ] = true;
                queue.Enqueue(new Vector2Int(nextX, nextZ));
            }
        }

        return region;
    }
    
    public void RepairConnectivity()
    {
        IsRepaired = false;
        if (!hasAnalyzed)
        {
            Debug.LogError("请先执行连通性检测！");
            return;
        }

        if (largestRegion.Count == 0)
        {
            Debug.LogError("地图中没有可用地面，无法修复！");
            return;
        }

        CellType[,] map = dungeonGenerator.Map;

        int width = dungeonGenerator.width;
        int height = dungeonGenerator.height;

        // 标记最大连通区域中的格子
        bool[,] keepFloor = new bool[width, height];

        foreach (Vector2Int position in largestRegion)
        {
            keepFloor[position.x, position.y] = true;
        }

        int removedCount = 0;

        // 最大连通区域之外的地面全部变成墙壁
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                if (map[x, z] == CellType.Floor &&
                    !keepFloor[x, z])
                {
                    map[x, z] = CellType.Wall;
                    removedCount++;
                }
            }
        }

        Debug.Log("========== 地图连通性修复 ==========");
        Debug.Log("转换为墙壁的孤立地面数量：" + removedCount);
        Debug.Log("修复后地面数量：" + largestRegion.Count);
        Debug.Log("修复后连通区域数量：1");
        Debug.Log("==================================");

        // 重新生成场景中的地面和墙壁
        if (dungeonVisualizer != null)
        {
            dungeonVisualizer.RefreshMap();
        }
        else
        {
            Debug.LogWarning(
                "没有设置 Dungeon Visualizer，地图数据已修复，" +
                "但场景尚未刷新。"
            );
        }
        IsRepaired = true;
        Debug.Log("地图连通性修复状态：完成");
    }

    // 重新检测并修复当前地图的连通性
    public void RebuildConnectivity()
    {
        Debug.Log("========== 开始重新检测地图连通性 ==========");

        // 重置检测状态
        IsRepaired = false;
        hasAnalyzed = false;

        // 重新执行 BFS 连通区域检测
        AnalyzeConnectivity();

        // 修复孤立区域，并刷新地图场景
        RepairConnectivity();

        if (IsRepaired)
        {
            Debug.Log("新地图连通性检测与修复完成！");
        }
        else
        {
            Debug.LogError("新地图连通性修复失败！");
        }
    }

}
