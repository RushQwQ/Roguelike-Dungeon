
using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    [Header("玩家引用")]
    public Transform player;

    [Header("攻击设置")]
    public float attackRange = 1.5f;
    public float attackDamage = 10f;
    public float attackInterval = 1f;

    private float nextAttackTime = 0f;

    // 由 EnemyAI 在攻击状态中调用
    public void TryAttack()
    {
        if (player == null)
            return;

        PlayerHealth playerHealth =
            player.GetComponent<PlayerHealth>();

        if (playerHealth == null)
            return;

        Vector3 direction =
            player.position - transform.position;

        direction.y = 0f;

        float distance = direction.magnitude;

        if (distance > attackRange)
            return;

        if (Time.time < nextAttackTime)
            return;

        Attack(playerHealth);

        nextAttackTime = Time.time + attackInterval;
    }

    private void Attack(PlayerHealth playerHealth)
    {
        Debug.Log("敌人攻击玩家！");
        playerHealth.TakeDamage(attackDamage);
    }
}
