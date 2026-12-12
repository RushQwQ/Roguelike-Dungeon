
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{
    [Header("游戏结束界面")]
    public GameObject gameOverPanel;

    private void Start()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        // 确保游戏开始时恢复正常时间
        Time.timeScale = 1f;
    }

    private void OnEnable()
    {
        PlayerHealth.OnPlayerDied += ShowGameOver;
    }

    private void OnDisable()
    {
        PlayerHealth.OnPlayerDied -= ShowGameOver;
    }

    // 玩家死亡时调用
    private void ShowGameOver()
    {
        Debug.Log("显示游戏结束界面");

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        // 暂停游戏
        Time.timeScale = 0f;

        // 恢复鼠标，允许点击结算按钮
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    // 重新开始：返回主菜单
    public void RestartGame()
    {
        Debug.Log("重新开始，返回武器选择主菜单");

        // 恢复时间
        Time.timeScale = 1f;

        // 恢复鼠标
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // 重新加载当前场景
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }
}
