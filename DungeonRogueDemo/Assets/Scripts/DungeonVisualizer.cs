
using System.Collections;
using UnityEngine;

public class DungeonVisualizer : MonoBehaviour
{
    [Header("地图生成器")]
    public DungeonGenerator dungeonGenerator;

    [Header("地图 Prefab")]
    public GameObject floorPrefab;
    public GameObject wallPrefab;

    [Header("生成设置")]
    public float floorHeight = -0.1f;
    public float wallHeight = 1f;

    private bool hasGenerated = false;

    IEnumerator Start()
    {
        // 等待 DungeonGenerator 完成地图数据初始化
        while (dungeonGenerator == null ||
               dungeonGenerator.Map == null)
        {
            yield return null;
        }

        GenerateMap();
    }

    public void GenerateMap()
    {
        if (hasGenerated)
        {
            Debug.LogWarning("地图已经生成过！");
            return;
        }

        if (floorPrefab == null || wallPrefab == null)
        {
            Debug.LogError("请设置 Floor Prefab 和 Wall Prefab！");
            return;
        }

        CellType[,] map = dungeonGenerator.Map;

        int width = dungeonGenerator.width;
        int height = dungeonGenerator.height;
        float cellSize = dungeonGenerator.cellSize;

        int floorCount = 0;
        int wallCount = 0;

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                // 将地图坐标转换为以原点为中心的世界坐标
                Vector3 position = new Vector3(
                    (x - width / 2f + 0.5f) * cellSize,
                    0f,
                    (z - height / 2f + 0.5f) * cellSize
                );

                if (map[x, z] == CellType.Wall)
                {
                    position.y = wallHeight;

                    GameObject wall = Instantiate(
                        wallPrefab,
                        position,
                        Quaternion.identity,
                        transform
                    );

                    wall.transform.localScale =
                        new Vector3(cellSize, 2f, cellSize);

                    wallCount++;
                }
                else
                {
                    position.y = floorHeight;

                    GameObject floor = Instantiate(
                        floorPrefab,
                        position,
                        Quaternion.identity,
                        transform
                    );

                    floor.transform.localScale =
                        new Vector3(cellSize, 0.2f, cellSize);

                    floorCount++;
                }
            }
        }

        hasGenerated = true;

        Debug.Log("地牢场景生成完成！");
        Debug.Log("地面数量：" + floorCount);
        Debug.Log("墙壁数量：" + wallCount);
        Debug.Log("总格子数量：" + (floorCount + wallCount));
    }

    // 清理旧地图并重新绘制当前地图数据
    public void RefreshMap()
    {
        // 删除之前生成的所有地面和墙壁
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        // 重置生成状态
        hasGenerated = false;

        // 根据当前地图数据重新生成场景
        GenerateMap();

        Debug.Log("地图场景刷新完成！");
    }

}
