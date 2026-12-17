
using System;
using System.Collections.Generic;
using System.Globalization;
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

    [Header("实验控制")]
    public int baseSeed = 20261210;
    public int testCount = 100;

    [Header("参数扫描范围")]
    public float[] wallFillRates = { 0.40f, 0.45f, 0.50f };
    public int[] caIterations = { 2, 3, 4 };
    public float[] poissonDistances = { 3f, 4f, 5f };

    [Header("实验状态")]
    public bool isRunning = false;

    private class MapResult
    {
        public int groupIndex;
        public float wallFillRate;
        public int iterations;
        public float poissonR;
        public int seed;

        public int rawRegions;
        public int rawFloors;
        public int finalFloors;
        public int poissonCount;

        public bool connectedBeforeRepair;
        public double timeMs;
    }

    private class GroupResult
    {
        public int groupIndex;
        public float wallFillRate;
        public int iterations;
        public float poissonR;

        public int connectedCount;

        public long totalRawFloors;
        public long totalFinalFloors;
        public long totalPoissonCount;
        public long totalRawRegions;

        public List<double> times = new List<double>();
    }

    [ContextMenu("运行27组参数扫描实验")]
    public void RunParameterScan()
    {
        if (isRunning)
        {
            UnityEngine.Debug.LogWarning("实验正在运行！");
            return;
        }

        if (!CheckReferences())
            return;

        if (!CheckExperimentParameters())
            return;

        isRunning = true;

        // 保存原始状态
        UnityEngine.Random.State oldRandomState =
            UnityEngine.Random.state;

        float oldWallFillRate =
            dungeonGenerator.initialWallChance;

        int oldIterations =
            dungeonGenerator.smoothingIterations;

        float oldPoissonDistance =
            poissonDiskSampler.minDistance;

        bool oldDebugMarkers =
            poissonDiskSampler.showDebugMarkers;

        DungeonVisualizer oldVisualizer =
            dungeonConnectivity.dungeonVisualizer;

        Vector2Int oldSpawnPoint =
            pointGenerator.playerSpawnPoint;

        Vector2Int oldExitPoint =
            pointGenerator.exitPoint;

        bool oldLogEnabled =
            UnityEngine.Debug.unityLogger.logEnabled;

        List<MapResult> mapResults =
            new List<MapResult>();

        List<GroupResult> groupResults =
            new List<GroupResult>();

        Exception experimentException = null;

        int groupIndex = 0;

        try
        {
            // 关闭调试显示和场景可视化
            poissonDiskSampler.showDebugMarkers = false;
            dungeonConnectivity.dungeonVisualizer = null;

            // 减少实验过程中的日志干扰
            UnityEngine.Debug.unityLogger.logEnabled = false;

            Stopwatch stopwatch = new Stopwatch();

            // 三层循环：填充率 × CA迭代次数 × 泊松间距
            foreach (float wallRate in wallFillRates)
            {
                foreach (int iterations in caIterations)
                {
                    foreach (float poissonR in poissonDistances)
                    {
                        groupIndex++;

                        // 设置当前组合参数
                        dungeonGenerator.initialWallChance =
                            wallRate;

                        dungeonGenerator.smoothingIterations =
                            iterations;

                        poissonDiskSampler.minDistance =
                            poissonR;

                        GroupResult group = new GroupResult();

                        group.groupIndex = groupIndex;
                        group.wallFillRate = wallRate;
                        group.iterations = iterations;
                        group.poissonR = poissonR;

                        // 每组单独预热一张地图，不计入正式数据
                        int warmupSeed =
                            baseSeed + 1000000 + groupIndex;

                        UnityEngine.Random.InitState(warmupSeed);

                        RunSingleMap(stopwatch);

                        // 正式运行指定数量的地图
                        for (int i = 0; i < testCount; i++)
                        {
                            int seed =
                                baseSeed +
                                (groupIndex - 1) * testCount +
                                i;

                            UnityEngine.Random.InitState(seed);

                            MapResult result =
                                RunSingleMap(stopwatch);

                            result.groupIndex = groupIndex;
                            result.wallFillRate = wallRate;
                            result.iterations = iterations;
                            result.poissonR = poissonR;
                            result.seed = seed;

                            mapResults.Add(result);

                            if (result.connectedBeforeRepair)
                            {
                                group.connectedCount++;
                            }

                            group.totalRawFloors +=
                                result.rawFloors;

                            group.totalFinalFloors +=
                                result.finalFloors;

                            group.totalPoissonCount +=
                                result.poissonCount;

                            group.totalRawRegions +=
                                result.rawRegions;

                            group.times.Add(result.timeMs);
                        }

                        groupResults.Add(group);
                    }
                }
            }
        }
        catch (Exception e)
        {
            experimentException = e;
        }
        finally
        {
            // 恢复所有原始设置
            UnityEngine.Random.state = oldRandomState;

            dungeonGenerator.initialWallChance =
                oldWallFillRate;

            dungeonGenerator.smoothingIterations =
                oldIterations;

            poissonDiskSampler.minDistance =
                oldPoissonDistance;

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

        if (experimentException != null)
        {
            UnityEngine.Debug.LogError(
                "参数扫描实验发生异常，数据可能不完整：\n" +
                experimentException
            );

            return;
        }

        int expectedCount =
            wallFillRates.Length *
            caIterations.Length *
            poissonDistances.Length *
            testCount;

        if (mapResults.Count != expectedCount)
        {
            UnityEngine.Debug.LogError(
                "实验数据数量不正确！实际：" +
                mapResults.Count +
                "，预期：" + expectedCount
            );

            return;
        }

        if (groupResults.Count !=
            wallFillRates.Length *
            caIterations.Length *
            poissonDistances.Length)
        {
            UnityEngine.Debug.LogError(
                "实验参数组合数量不正确，无法导出完整结果！"
            );

            return;
        }

        ExportResults(mapResults, groupResults);

        UnityEngine.Debug.Log(
            "参数扫描实验完成！组合数：" +
            groupResults.Count +
            "，正式地图数量：" +
            mapResults.Count
        );
    }

    // 执行单张地图的完整实验
    private MapResult RunSingleMap(Stopwatch stopwatch)
    {
        MapResult result = new MapResult();

        stopwatch.Restart();

        // 1. 生成随机地图并执行CA
        dungeonGenerator.GenerateMap();

        // 2. 修复前进行连通性分析
        dungeonConnectivity.AnalyzeConnectivity();

        result.rawRegions =
            dungeonConnectivity.RegionCount;

        result.rawFloors =
            dungeonConnectivity.TotalFloorCount;

        result.connectedBeforeRepair =
            dungeonConnectivity.IsInitiallyConnected;

        // 3. 执行最大连通区域修复
        dungeonConnectivity.RepairConnectivity();

        result.finalFloors =
            dungeonConnectivity.largestRegion.Count;

        if (result.finalFloors <= 0)
        {
            throw new Exception(
                "地图修复后没有可走区域，无法继续泊松采样。"
            );
        }

        // 4. 设置出生点和出口点
        SetBenchmarkPoints();

        // 5. 执行泊松圆盘采样
        poissonDiskSampler.GenerateSamples();

        result.poissonCount =
            poissonDiskSampler.samplePositions.Count;

        stopwatch.Stop();

        result.timeMs =
            stopwatch.Elapsed.TotalMilliseconds;

        return result;
    }

    // 从最大连通区域中选取相距较远的两个格子
    private void SetBenchmarkPoints()
    {
        List<Vector2Int> region =
            dungeonConnectivity.largestRegion;

        if (region == null || region.Count == 0)
        {
            throw new Exception("最大连通区域为空！");
        }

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

    // 计算中位数P50
    private double CalculateP50(List<double> values)
    {
        if (values == null || values.Count == 0)
            return 0;

        List<double> sorted =
            new List<double>(values);

        sorted.Sort();

        int count = sorted.Count;

        if (count % 2 == 1)
        {
            return sorted[count / 2];
        }

        return (
            sorted[count / 2 - 1] +
            sorted[count / 2]
        ) / 2.0;
    }

    // 最近秩法计算P95
    private double CalculateP95(List<double> values)
    {
        if (values == null || values.Count == 0)
            return 0;

        List<double> sorted =
            new List<double>(values);

        sorted.Sort();

        int index =
            Mathf.CeilToInt(sorted.Count * 0.95f) - 1;

        index = Mathf.Clamp(
            index,
            0,
            sorted.Count - 1
        );

        return sorted[index];
    }

    // 使用统一的小数点格式，避免CSV区域设置问题
    private string Number(double value, string format)
    {
        return value.ToString(
            format,
            CultureInfo.InvariantCulture
        );
    }

    // 导出逐张数据和分组汇总数据
    private void ExportResults(
        List<MapResult> mapResults,
        List<GroupResult> groupResults)
    {
        StringBuilder detailCsv = new StringBuilder();

        detailCsv.AppendLine(
            "Group,WallFillRate,CAIterations,PoissonR," +
            "Seed,RawRegions,RawFloorCount,FinalFloorCount," +
            "PoissonSampleCount,ConnectedBeforeRepair,TimeMs"
        );

        foreach (MapResult r in mapResults)
        {
            detailCsv.AppendLine(
                r.groupIndex + "," +
                Number(r.wallFillRate, "F2") + "," +
                r.iterations + "," +
                Number(r.poissonR, "F2") + "," +
                r.seed + "," +
                r.rawRegions + "," +
                r.rawFloors + "," +
                r.finalFloors + "," +
                r.poissonCount + "," +
                r.connectedBeforeRepair + "," +
                Number(r.timeMs, "F4")
            );
        }

        StringBuilder summaryCsv = new StringBuilder();

        summaryCsv.AppendLine(
            "Group,WallFillRate,CAIterations,PoissonR," +
            "TestCount,ConnectedRatePercent," +
            "AverageRawFloorCount,AverageFinalFloorCount," +
            "AverageRawRegions,AveragePoissonCount," +
            "AverageTimeMs,P50TimeMs,P95TimeMs," +
            "MinTimeMs,MaxTimeMs"
        );

        StringBuilder report = new StringBuilder();

        report.AppendLine(
            "========== 地牢参数扫描实验结果 =========="
        );

        report.AppendLine(
            "运行环境：" +
            (Application.isEditor
                ? "Unity Editor"
                : "Standalone Build（具体构建类型未记录）")
        );

        report.AppendLine(
            "参数组合数量：" + groupResults.Count
        );

        report.AppendLine(
            "每组正式地图数量：" + testCount
        );

        report.AppendLine(
            "每组预热地图数量：1（不计入统计）"
        );

        report.AppendLine(
            "预热策略：每组参数组合单独预热"
        );

        report.AppendLine(
            "计时范围：地图生成、连通性分析与修复、泊松采样"
        );

        report.AppendLine(
            "不包含：场景可视化和调试标记实例化"
        );

        report.AppendLine(
            "P50：偶数样本取中间两个值的平均数"
        );

        report.AppendLine(
            "P95：最近秩法"
        );

        report.AppendLine("------------------------------------------");

        foreach (GroupResult g in groupResults)
        {
            double count = g.times.Count;

            if (count == 0)
            {
                throw new Exception(
                    "第" + g.groupIndex + "组没有有效耗时数据。"
                );
            }

            double connectedRate =
                g.connectedCount / count * 100.0;

            double avgRawFloors =
                g.totalRawFloors / count;

            double avgFinalFloors =
                g.totalFinalFloors / count;

            double avgRegions =
                g.totalRawRegions / count;

            double avgPoisson =
                g.totalPoissonCount / count;

            double avgTime = 0;

            double minTime = double.MaxValue;
            double maxTime = double.MinValue;

            foreach (double time in g.times)
            {
                avgTime += time;

                if (time < minTime)
                    minTime = time;

                if (time > maxTime)
                    maxTime = time;
            }

            avgTime /= count;

            double p50 = CalculateP50(g.times);
            double p95 = CalculateP95(g.times);

            summaryCsv.AppendLine(
                g.groupIndex + "," +
                Number(g.wallFillRate, "F2") + "," +
                g.iterations + "," +
                Number(g.poissonR, "F2") + "," +
                g.times.Count + "," +
                Number(connectedRate, "F2") + "," +
                Number(avgRawFloors, "F2") + "," +
                Number(avgFinalFloors, "F2") + "," +
                Number(avgRegions, "F2") + "," +
                Number(avgPoisson, "F2") + "," +
                Number(avgTime, "F4") + "," +
                Number(p50, "F4") + "," +
                Number(p95, "F4") + "," +
                Number(minTime, "F4") + "," +
                Number(maxTime, "F4")
            );

            report.AppendLine(
                "组" + g.groupIndex +
                " | 填充率：" + Number(g.wallFillRate, "F2") +
                " | CA：" + g.iterations +
                " | r：" + Number(g.poissonR, "F1") +
                " | 连通率：" + Number(connectedRate, "F2") + "%" +
                " | 平均可走格数：" + Number(avgFinalFloors, "F2") +
                " | 平均采样点数：" + Number(avgPoisson, "F2") +
                " | 均值：" + Number(avgTime, "F4") + "ms" +
                " | P50：" + Number(p50, "F4") + "ms" +
                " | P95：" + Number(p95, "F4") + "ms" +
                " | 最大：" + Number(maxTime, "F4") + "ms"
            );
        }

        report.AppendLine(
            "=========================================="
        );

        string directory =
            Application.persistentDataPath;

        string detailPath = Path.Combine(
            directory,
            "DungeonParameterScan_Detail.csv"
        );

        string summaryPath = Path.Combine(
            directory,
            "DungeonParameterScan_Summary.csv"
        );

        File.WriteAllText(
            detailPath,
            detailCsv.ToString(),
            Encoding.UTF8
        );

        File.WriteAllText(
            summaryPath,
            summaryCsv.ToString(),
            Encoding.UTF8
        );

        UnityEngine.Debug.Log(report.ToString());

        UnityEngine.Debug.Log(
            "逐张地图数据：" + detailPath
        );

        UnityEngine.Debug.Log(
            "27组汇总数据：" + summaryPath
        );
    }

    // 检查实验参数是否合法
    private bool CheckExperimentParameters()
    {
        if (testCount <= 0)
        {
            UnityEngine.Debug.LogError(
                "每组实验数量必须大于0！"
            );
            return false;
        }

        foreach (float rate in wallFillRates)
        {
            if (rate <= 0f || rate >= 1f)
            {
                UnityEngine.Debug.LogError(
                    "墙体填充率必须在0和1之间！"
                );
                return false;
            }
        }

        foreach (int iterations in caIterations)
        {
            if (iterations < 0)
            {
                UnityEngine.Debug.LogError(
                    "CA迭代次数不能小于0！"
                );
                return false;
            }
        }

        foreach (float distance in poissonDistances)
        {
            if (distance <= 0f)
            {
                UnityEngine.Debug.LogError(
                    "泊松最小间距必须大于0！"
                );
                return false;
            }
        }

        return true;
    }

    // 检查实验对象引用
    private bool CheckReferences()
    {
        if (dungeonGenerator == null ||
            dungeonConnectivity == null ||
            poissonDiskSampler == null ||
            pointGenerator == null)
        {
            UnityEngine.Debug.LogError(
                "DungeonBenchmark：请配置所有实验对象引用！"
            );

            return false;
        }

        if (dungeonConnectivity.dungeonGenerator !=
            dungeonGenerator)
        {
            UnityEngine.Debug.LogError(
                "DungeonConnectivity 的生成器引用不一致！"
            );

            return false;
        }

        if (poissonDiskSampler.dungeonConnectivity !=
            dungeonConnectivity)
        {
            UnityEngine.Debug.LogError(
                "PoissonDiskSampler 的连通性引用不一致！"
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
