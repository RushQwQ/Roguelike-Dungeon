
using System.Collections;
using UnityEngine;

public class DungeonRegenerationManager : MonoBehaviour
{
    [Header("地牢生成模块")]
    public DungeonGenerator dungeonGenerator;
    public DungeonConnectivity dungeonConnectivity;
    public DungeonPointGenerator dungeonPointGenerator;
    public DungeonVisualizer dungeonVisualizer;
    public PoissonDiskSampler poissonDiskSampler;

    [Header("敌人管理")]
    public EnemySpawner enemySpawner;
    public WaveManager waveManager;

    [Header("玩家控制")]
    public PlayerMovement playerMovement;
    public PlayerFire playerFire;

    private bool isRegenerating = false;
    private bool isInitialDungeonReady = false;
    private bool startRequested = false;
    private bool hasStartedGame = false;

    public bool IsRegenerating => isRegenerating;
    public bool IsInitialDungeonReady => isInitialDungeonReady;
    public bool HasStartedGame => hasStartedGame;

    private IEnumerator Start()
    {
        // 游戏启动时，先禁止玩家移动和射击
        SetPlayerControl(false);

        Debug.Log("等待初始地牢生成完成……");

        // 1. 等待地图数据生成
        while (dungeonGenerator == null ||
            dungeonGenerator.Map == null)
        {
            yield return null;
        }

        // 2. 等待连通性修复
        while (dungeonConnectivity == null ||
            !dungeonConnectivity.IsRepaired)
        {
            yield return null;
        }

        // 3. 等待玩家出生点和出口位置生成
        while (dungeonPointGenerator == null ||
            !dungeonPointGenerator.IsGenerated)
        {
            yield return null;
        }

        // 4. 等待泊松采样点生成
        float waitTime = 0f;

        while ((poissonDiskSampler == null ||
                poissonDiskSampler.samplePositions == null ||
                poissonDiskSampler.samplePositions.Count == 0)
            && waitTime < 10f)
        {
            waitTime += Time.deltaTime;
            yield return null;
        }

        if (poissonDiskSampler == null ||
            poissonDiskSampler.samplePositions == null ||
            poissonDiskSampler.samplePositions.Count == 0)
        {
            Debug.LogError("初始地牢没有生成有效采样点，无法启动第一波！");
            yield break;
        }

        if (waveManager == null)
        {
            Debug.LogError("没有配置 WaveManager，无法启动第一波！");
            yield break;
        }

        // 地图准备完成，但不再自动开始第一波
        isInitialDungeonReady = true;

        Debug.Log("初始地牢准备完成，等待玩家点击开始游戏。");

        // 如果玩家已经提前点击开始，则启动游戏
        if (startRequested)
        {
            StartFirstWave();
        }
    }

    // 由主菜单的开始按钮调用
    public void StartGame()
    {
        if (hasStartedGame)
        {
            Debug.LogWarning("游戏已经开始，不能重复启动！");
            return;
        }

        startRequested = true;

        if (!isInitialDungeonReady)
        {
            Debug.Log("地牢仍在准备中，请稍候……");
            return;
        }

        StartFirstWave();
    }

    // 正式启动第一波
    private void StartFirstWave()
    {
        if (hasStartedGame)
            return;

        if (waveManager == null)
        {
            Debug.LogError("没有配置 WaveManager！");
            return;
        }

        hasStartedGame = true;

        Debug.Log("玩家开始游戏，启动第一波！");

        waveManager.StartWave();

        // 启动成功后恢复玩家控制
        if (waveManager.isWaveActive)
        {
            SetPlayerControl(true);
        }
        else
        {
            hasStartedGame = false;
            Debug.LogError("第一波启动失败，请检查 WaveManager 和 EnemySpawner！");
        }
    }

    // 开始重新生成地牢
    public void RegenerateDungeon()
    {
        if (isRegenerating)
        {
            Debug.LogWarning("地牢正在重新生成，请勿重复操作！");
            return;
        }

        StartCoroutine(RegenerateDungeonCoroutine());
    }

    private IEnumerator RegenerateDungeonCoroutine()
    {
        isRegenerating = true;

        Debug.Log("========== 开始重新生成地牢 ==========");

        SetPlayerControl(false);

        // 1. 清理旧敌人
        if (enemySpawner != null)
        {
            enemySpawner.ClearEnemies();
        }

        yield return null;

        // 2. 生成新的地图数据
        dungeonGenerator.GenerateMap();

        // 3. 重新检测连通性并修复地图
        dungeonConnectivity.RebuildConnectivity();

        if (!dungeonConnectivity.IsRepaired)
        {
            Debug.LogError("新地图连通性修复失败！");
            FinishRegeneration();
            yield break;
        }

        yield return null;

        // 4. 重新计算玩家出生点和出口位置
        dungeonPointGenerator.RegeneratePoints();

        yield return null;

        if (!dungeonPointGenerator.IsGenerated)
        {
            Debug.LogError("新地图点位生成失败！");
            FinishRegeneration();
            yield break;
        }

        // 5. 重新生成泊松圆盘采样点
        poissonDiskSampler.RegenerateSamples();

        // 6. 开始新地图对应的下一波
        if (waveManager == null)
        {
            Debug.LogError("DungeonRegenerationManager 没有配置 WaveManager！");
            FinishRegeneration();
            yield break;
        }

        waveManager.StartWave();

        Debug.Log("========== 新地牢生成完成，下一波开始！ ==========");

        FinishRegeneration();
    }

    private void FinishRegeneration()
    {
        SetPlayerControl(true);
        isRegenerating = false;
    }

    private void SetPlayerControl(bool enabled)
    {
        if (playerMovement != null)
        {
            playerMovement.enabled = enabled;
        }

        if (playerFire != null)
        {
            playerFire.enabled = enabled;
        }
    }
}
