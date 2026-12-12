
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;

using Stopwatch = System.Diagnostics.Stopwatch;

public class DungeonBenchmark : MonoBehaviour
{
    [Header("实验对象")]
    public DungeonGenerator dungeonGenerator;
    public DungeonConnectivity dungeonConnectivity;
    public PoissonDiskSampler poissonDiskSampler;
    public DungeonPointGenerator pointGenerator;

    [Header("实验参数")]
    public int baseSeed = 20261210;
    public int testCount = 100;

    [Header("实验状态")]
    public bool isRunning = false;

    [ContextMenu("运行100层固定种子实验")]
    public void RunBenchmark()
    {
        if (isRunning)
        {
            UnityEngine.Debug.LogWarning("实验正在运行！");
            return;
        }

        if (!CheckReferences())
            return;

        isRunning = true;

        // 保存原有设置，实验结束后恢复
        var oldRandomState = UnityEngine.Random.state;
        bool oldDebugMarkers = poissonDiskSampler.showDebugMarkers;
        DungeonVisualizer oldVisualizer =
            dungeonConnectivity.dungeonVisualizer;

        Vector2Int oldSpawnPoint = pointGenerator.playerSpawnPoint;
        Vector2Int oldExitPoint = pointGenerator.exitPoint;

        bool oldLogEnabled = UnityEngine.Debug.unityLogger.logEnabled;

        List<string> csvRows = new List<string>();

        int connectedCount = 0;
        int completedCount = 0;
        double totalTime = 0;

        long totalRawFloors = 0;
        long totalFinalFloors = 0;
        long totalRegions = 0;
        long totalSamples = 0;

        csvRows.Add(
            "Seed,RawRegions,RawFloorCount,FinalFloorCount," +
            "PoissonSampleCount,ConnectedBeforeRepair,TimeMs"
        );

        try
        {
            // 关闭调试标记，避免创建大量球体影响耗时
            poissonDiskSampler.showDebugMarkers = false;

            // 不刷新场景中的 Prefab，只统计算法耗时
            dungeonConnectivity.dungeonVisualizer = null;

            // 减少100次实验产生的大量普通日志
            UnityEngine.Debug.unityLogger.logEnabled = false;

            Stopwatch stopwatch = new Stopwatch();

            for (int i = 0; i < testCount; i++)
            {
                int seed = baseSeed + i;

                // 每张地图使用独立且可复现的种子
                UnityEngine.Random.InitState(seed);

                stopwatch.Restart();

                // 1. 生成随机地图并执行CA
                dungeonGenerator.GenerateMap();

                // 2. 修复前执行BFS分析
                dungeonConnectivity.AnalyzeConnectivity();

                int rawRegions =
                    dungeonConnectivity.RegionCount;

                int rawFloors =
                    dungeonConnectivity.TotalFloorCount;

                bool connected =
                    dungeonConnectivity.IsInitiallyConnected;

                if (connected)
                    connectedCount++;

                // 3. 记录原始连通区域数量和地面数量
                totalRegions += rawRegions;
                totalRawFloors += rawFloors;

                // 4. 执行最大连通区域修复
                dungeonConnectivity.RepairConnectivity();

                int finalFloors =
                    dungeonConnectivity.largestRegion.Count;

                totalFinalFloors += finalFloors;

                // 5. 为泊松采样设置本张地图的出生点和出口点
                if (finalFloors > 0)
                {
                    SetBenchmarkPoints();
                }

                // 6. 执行当前项目中的Bridson泊松采样
                poissonDiskSampler.GenerateSamples();

                int sampleCount =
                    poissonDiskSampler.samplePositions.Count;

                totalSamples += sampleCount;

                stopwatch.Stop();

                double elapsedMs =
                    stopwatch.Elapsed.TotalMilliseconds;

                totalTime += elapsedMs;

                csvRows.Add(
                    seed + "," +
                    rawRegions + "," +
                    rawFloors + "," +
                    finalFloors + "," +
                    sampleCount + "," +
                    connected + "," +
                    elapsedMs.ToString("F4")
                );
                completedCount++;
            }
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogError(
                "实验发生异常：" + e
            );
        }
        finally
        {
            // 恢复原有设置
            UnityEngine.Random.state = oldRandomState;

            poissonDiskSampler.showDebugMarkers =
                oldDebugMarkers;

            dungeonConnectivity.dungeonVisualizer =
                oldVisualizer;

            pointGenerator.playerSpawnPoint =
                oldSpawnPoint;

            pointGenerator.exitPoint =
                oldExitPoint;

            UnityEngine.Debug.unityLogger.logEnabled =
                oldLogEnabled;

            isRunning = false;
        }
        if (completedCount != testCount)
        {
            UnityEngine.Debug.LogError(
                "实验未完整完成！实际完成：" +
                completedCount + "/" + testCount +
                "。本次数据不能作为完整100层实验结果。"
            );
            return;
        }
        if (csvRows.Count <= 1)
        {
            UnityEngine.Debug.LogError(
                "实验没有产生有效数据！"
            );
            return;
        }

        // 计算平均值
        double averageTime = totalTime / testCount;
        double averageRawFloors =
            (double)totalRawFloors / testCount;

        double averageFinalFloors =
            (double)totalFinalFloors / testCount;

        double averageRegions =
            (double)totalRegions / testCount;

        double averageSamples =
            (double)totalSamples / testCount;

        double passRate =
            (double)connectedCount / testCount * 100.0;

        // 输出实验汇总
        StringBuilder report = new StringBuilder();

        report.AppendLine("========== 100层地牢生成实验结果 ==========");
        report.AppendLine("地图尺寸：" +
            dungeonGenerator.width + " × " +
            dungeonGenerator.height);

        report.AppendLine("CA迭代轮数：" +
            dungeonGenerator.smoothingIterations);

        report.AppendLine("初始墙体填充率：" +
            dungeonGenerator.initialWallChance);

        report.AppendLine("泊松最小间距 r：" +
            poissonDiskSampler.minDistance);

        report.AppendLine("实验地图数量：" + testCount);
        report.AppendLine("基础随机种子：" + baseSeed);

        report.AppendLine("修复前连通性通过率：" +
            passRate.ToString("F2") + "%");

        report.AppendLine("平均修复前地面格数：" +
            averageRawFloors.ToString("F2"));

        report.AppendLine("平均修复后可走格数：" +
            averageFinalFloors.ToString("F2"));

        report.AppendLine("平均修复前连通区域数：" +
            averageRegions.ToString("F2"));

        report.AppendLine("平均泊松采样点数：" +
            averageSamples.ToString("F2"));

        report.AppendLine("平均单层算法耗时：" +
            averageTime.ToString("F4") + " ms");

        report.AppendLine("100层总算法耗时：" +
            totalTime.ToString("F2") + " ms");

        report.AppendLine("==========================================");

        UnityEngine.Debug.Log(report.ToString());

        // 导出CSV
        string filePath = Path.Combine(
            Application.persistentDataPath,
            "DungeonBenchmark_100Layers.csv"
        );

        File.WriteAllText(
            filePath,
            string.Join(Environment.NewLine, csvRows),
            Encoding.UTF8
        );

        UnityEngine.Debug.Log(
            "100层逐层实验数据已导出：" + filePath
        );
    }

    // 从最大连通区域选择相距最远的两个格子
    private void SetBenchmarkPoints()
    {
        List<Vector2Int> region =
            dungeonConnectivity.largestRegion;

        Vector2Int first = region[0];
        Vector2Int farthest = first;

        int maxDistance = -1;

        foreach (Vector2Int point in region)
        {
            int dx = point.x - first.x;
            int dz = point.y - first.y;

            int distance = dx * dx + dz * dz;

            if (distance > maxDistance)
            {
                maxDistance = distance;
                farthest = point;
            }
        }

        pointGenerator.playerSpawnPoint = first;
        pointGenerator.exitPoint = farthest;
    }

    private bool CheckReferences()
    {
        if (dungeonGenerator == null ||
            dungeonConnectivity == null ||
            poissonDiskSampler == null ||
            pointGenerator == null)
        {
            UnityEngine.Debug.LogError(
                "DungeonBenchmark：请先配置所有实验对象引用！"
            );

            return false;
        }

        if (testCount <= 0)
        {
            UnityEngine.Debug.LogError(
                "实验数量必须大于0！"
            );

            return false;
        }

        if (dungeonConnectivity.dungeonGenerator !=
            dungeonGenerator)
        {
            UnityEngine.Debug.LogError(
                "DungeonConnectivity 引用的 DungeonGenerator 不一致！"
            );

            return false;
        }

        if (poissonDiskSampler.dungeonConnectivity !=
            dungeonConnectivity)
        {
            UnityEngine.Debug.LogError(
                "PoissonDiskSampler 的 DungeonConnectivity 引用不一致！"
            );

            return false;
        }

        if (poissonDiskSampler.pointGenerator !=
            pointGenerator)
        {
            UnityEngine.Debug.LogError(
                "PoissonDiskSampler 的 PointGenerator 引用不一致！"
            );

            return false;
        }

        return true;
    }
}
