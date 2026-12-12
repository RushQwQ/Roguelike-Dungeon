
using UnityEngine;

// 地牢格子的类型
public enum CellType
{
    Floor = 0,
    Wall = 1
}

public class DungeonGenerator : MonoBehaviour
{
    [Header("地图尺寸")]
    public int width = 51;
    public int height = 51;

    [Header("地图参数")]
    public float cellSize = 2f;

    [Header("细胞自动机参数")]
    [Range(0f, 1f)]
    public float initialWallChance = 0.45f;

    [Range(1, 10)]
    public int smoothingIterations = 5;

    [Range(1, 8)]
    public int wallThreshold = 5;

    // 地图二维数组
    private CellType[,] map;

    // 提供地图数据给其他脚本读取
    public CellType[,] Map => map;

    void Start()
    {
        GenerateMap();
    }

    // 生成完整地图
    public void GenerateMap()
    {
        if (width < 5 || height < 5)
        {
            Debug.LogError("地图宽度和高度不能小于 5！");
            return;
        }

        // 创建地图数组
        map = new CellType[width, height];

        // 随机初始化地图
        InitializeMap();

        // 执行多轮细胞自动机
        for (int i = 0; i < smoothingIterations; i++)
        {
            SmoothMap();
        }

        // 统计地图数据
        CountMapCells();
    }

    // 随机初始化地图
    void InitializeMap()
    {
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                // 最外圈固定为墙壁
                if (x == 0 || z == 0 ||
                    x == width - 1 ||
                    z == height - 1)
                {
                    map[x, z] = CellType.Wall;
                }
                else
                {
                    // 按概率随机生成墙壁
                    if (Random.value < initialWallChance)
                    {
                        map[x, z] = CellType.Wall;
                    }
                    else
                    {
                        map[x, z] = CellType.Floor;
                    }
                }
            }
        }

        Debug.Log("地图随机初始化完成！");
    }

    // 执行一轮细胞自动机
    void SmoothMap()
    {
        // 创建临时数组，避免更新时影响其他格子的判断
        CellType[,] newMap =
            new CellType[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                // 最外圈始终是墙壁
                if (x == 0 || z == 0 ||
                    x == width - 1 ||
                    z == height - 1)
                {
                    newMap[x, z] = CellType.Wall;
                    continue;
                }

                int wallCount =
                    GetSurroundingWallCount(x, z);

                if (wallCount >= wallThreshold)
                {
                    newMap[x, z] = CellType.Wall;
                }
                else
                {
                    newMap[x, z] = CellType.Floor;
                }
            }
        }

        // 一轮全部计算完成后，再替换原地图
        map = newMap;
    }

    // 统计周围 8 个格子的墙壁数量
    int GetSurroundingWallCount(int gridX, int gridZ)
    {
        int wallCount = 0;

        for (int offsetX = -1; offsetX <= 1; offsetX++)
        {
            for (int offsetZ = -1; offsetZ <= 1; offsetZ++)
            {
                // 不统计当前格子
                if (offsetX == 0 && offsetZ == 0)
                {
                    continue;
                }

                int neighborX = gridX + offsetX;
                int neighborZ = gridZ + offsetZ;

                // 超出地图范围，视为墙壁
                if (!IsInsideMap(neighborX, neighborZ))
                {
                    wallCount++;
                }
                else if (map[neighborX, neighborZ] == CellType.Wall)
                {
                    wallCount++;
                }
            }
        }

        return wallCount;
    }

    // 判断坐标是否在地图范围内
    public bool IsInsideMap(int x, int z)
    {
        return x >= 0 && x < width &&
               z >= 0 && z < height;
    }

    // 统计墙壁和地面数量
    void CountMapCells()
    {
        int wallCount = 0;
        int floorCount = 0;

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                if (map[x, z] == CellType.Wall)
                {
                    wallCount++;
                }
                else
                {
                    floorCount++;
                }
            }
        }

        Debug.Log("细胞自动机生成完成！");
        Debug.Log("地图尺寸：" + width + " × " + height);
        Debug.Log("墙壁数量：" + wallCount);
        Debug.Log("地面数量：" + floorCount);
        Debug.Log("细胞自动机迭代次数：" + smoothingIterations);
    }
}
