
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHealthUI : MonoBehaviour
{
    public PlayerHealth playerHealth;

    public Slider healthSlider;

    public TMP_Text healthText;

    void Update()
    {
        if (playerHealth == null ||
            healthSlider == null ||
            healthText == null)
        {
            return;
        }

        // 读取玩家当前生命值和最大生命值
        float current = playerHealth.CurrentHealth;
        float max = playerHealth.MaxHealth;

        // 更新血条范围和当前数值
        healthSlider.maxValue = max;
        healthSlider.value = current;

        // 更新文字
        healthText.text =
            Mathf.CeilToInt(current) + " / " +
            Mathf.CeilToInt(max);
    }
}
