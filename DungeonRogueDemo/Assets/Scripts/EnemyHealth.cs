
using System;
using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public float maxHealth = 30f;

    private float currentHealth;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    public static event Action OnEnemyKilled;

    private Renderer enemyRenderer;
    private Material enemyMaterial;
    private Color originalColor;
    private Coroutine flashCoroutine;

    void Awake()
    {
        // 获取敌人自身或子物体上的 Renderer
        enemyRenderer = GetComponentInChildren<Renderer>();

        if (enemyRenderer != null)
        {
            // 获取当前敌人的材质实例
            enemyMaterial = enemyRenderer.material;
            originalColor = enemyMaterial.color;
        }
    }

    void Start()
    {
        currentHealth = maxHealth;
        Debug.Log("敌人生成，当前生命值：" + currentHealth);
    }

    public void TakeDamage(float damage)
    {
        if (currentHealth <= 0f)
        {
            return;
        }

        currentHealth -= damage;
        currentHealth = Mathf.Max(0f, currentHealth);

        Debug.Log(
            "敌人受到 " + damage +
            " 点伤害，剩余生命值：" + currentHealth
        );

        // 播放受击变红效果
        if (enemyRenderer != null)
        {
            if (flashCoroutine != null)
            {
                StopCoroutine(flashCoroutine);
            }

            flashCoroutine = StartCoroutine(FlashRed());
        }

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    IEnumerator FlashRed()
    {
        enemyMaterial.color = Color.red;

        yield return new WaitForSeconds(0.15f);

        if (enemyMaterial != null)
        {
            enemyMaterial.color = originalColor;
        }

        flashCoroutine = null;
    }

    public void Heal(float amount)
    {
        if (currentHealth <= 0f)
        {
            return;
        }

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
    }

    void Die()
    {
        Debug.Log("敌人死亡！");

        OnEnemyKilled?.Invoke();

        Destroy(gameObject);
    }

    void OnDestroy()
    {
        // 清理材质实例，避免不必要的资源占用
        if (enemyMaterial != null)
        {
            Destroy(enemyMaterial);
        }
    }
}
