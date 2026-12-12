
using UnityEngine;

public class EnemyRangedAttack : MonoBehaviour
{
    [Header("引用")]
    public Transform player;
    public Transform firePoint;
    public GameObject bulletPrefab;

    [Header("攻击设置")]
    public float attackRange = 8f;
    public float attackDamage = 10f;
    public float bulletSpeed = 12f;
    public float attackInterval = 1.5f;

    private float nextAttackTime = 0f;

    public bool CanAttack()
    {
        if (player == null || firePoint == null || bulletPrefab == null)
            return false;

        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        return direction.magnitude <= attackRange;
    }

    public void TryAttack()
    {
        if (!CanAttack())
            return;

        if (Time.time < nextAttackTime)
            return;

        FireBullet();
        nextAttackTime = Time.time + attackInterval;
    }

    private void FireBullet()
    {
        Vector3 direction = player.position - firePoint.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();

        GameObject bullet = Instantiate(
            bulletPrefab,
            firePoint.position,
            Quaternion.LookRotation(direction)
        );

        EnemyBullet enemyBullet = bullet.GetComponent<EnemyBullet>();

        if (enemyBullet == null)
        {
            Debug.LogError("EnemyRangedAttack：子弹 Prefab 缺少 EnemyBullet 脚本！");
            Destroy(bullet);
            return;
        }

        enemyBullet.Initialize(
            direction,
            attackDamage,
            bulletSpeed,
            transform
        );

        Debug.Log("远程敌人发射子弹！");
    }
}
