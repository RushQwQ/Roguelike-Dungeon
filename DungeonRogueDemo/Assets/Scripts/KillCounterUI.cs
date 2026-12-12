
using UnityEngine;
using TMPro;

public class KillCounterUI : MonoBehaviour
{
    public TMP_Text killCountText;

    private int killCount = 0;

    void OnEnable()
    {
        // 监听敌人死亡事件
        EnemyHealth.OnEnemyKilled += AddKill;

        UpdateUI();
    }

    void OnDisable()
    {
        // 取消监听，避免重复订阅
        EnemyHealth.OnEnemyKilled -= AddKill;
    }

    void AddKill()
    {
        killCount++;

        Debug.Log("当前击杀数：" + killCount);

        UpdateUI();
    }

    void UpdateUI()
    {
        if (killCountText != null)
        {
            killCountText.text = "击杀数：" + killCount;
        }
    }
}