
using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthUI : MonoBehaviour
{
    public Slider healthSlider;

    private EnemyHealth enemyHealth;

    void Awake()
    {
        // 从父物体获取敌人生命值组件
        enemyHealth = GetComponentInParent<EnemyHealth>();
    }

    void LateUpdate()
    {
        if (enemyHealth == null || healthSlider == null)
        {
            return;
        }

        // 更新血条
        healthSlider.maxValue = enemyHealth.MaxHealth;
        healthSlider.value = enemyHealth.CurrentHealth;

        // 让血条始终面向摄像机
        if (Camera.main != null)
        {
            transform.rotation = Camera.main.transform.rotation;
        }
    }
}