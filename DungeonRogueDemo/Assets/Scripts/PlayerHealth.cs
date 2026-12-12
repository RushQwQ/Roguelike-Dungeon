
using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public float maxHealth = 100f;

    private float currentHealth;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    public static event Action OnPlayerDied;

    void Start()
    {
        currentHealth = maxHealth;
        Debug.Log("玩家生命值：" + currentHealth);
    }

    public void TakeDamage(float damage)
    {
        if (currentHealth <= 0f) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(0f, currentHealth);

        Debug.Log("玩家受到 " + damage +
                  " 点伤害，剩余生命值：" + currentHealth);

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (currentHealth <= 0f) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);

        Debug.Log("玩家恢复生命值，当前生命值：" + currentHealth);
    }

    public void IncreaseMaxHealth(float amount)
    {
        if (amount <= 0f)
            return;

        maxHealth += amount;
        currentHealth += amount;

        Debug.Log(
            "最大生命值提高：" + amount +
            "，当前生命值：" + currentHealth +
            "/" + maxHealth
        );
    }
    
    void Die()
    {
        Debug.Log("玩家死亡！");

        PlayerMovement movement = GetComponent<PlayerMovement>();
        PlayerFire fire = GetComponent<PlayerFire>();
        PlayerAim aim = GetComponent<PlayerAim>();

        if (movement != null) movement.enabled = false;
        if (fire != null) fire.enabled = false;
        if (aim != null) aim.enabled = false;

        OnPlayerDied?.Invoke();
    }
}
