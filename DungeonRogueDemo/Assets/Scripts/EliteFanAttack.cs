
using System.Collections;
using UnityEngine;

public class EliteFanAttack : MonoBehaviour
{
    [Header("组件引用")]
    public Transform player;
    public Transform firePoint;
    public GameObject bulletPrefab;

    [Header("弹幕设置")]
    public int bulletCount = 5;
    public float spreadAngle = 60f;
    public float bulletDamage = 10f;
    public float bulletSpeed = 12f;

    [Header("攻击设置")]
    public float attackRange = 200f;
    public float attackCooldown = 4f;
    public float chargeDuration = 0.7f;

    private float nextAttackTime = 0f;
    private bool isAttacking = false;

    public bool IsAttacking => isAttacking;

    public bool CanAttack()
    {
        if (player == null ||
            firePoint == null ||
            bulletPrefab == null)
            return false;

        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        return direction.magnitude <= attackRange;
    }

    public bool TryStartAttack()
    {
        if (isAttacking)
            return false;

        if (Time.time < nextAttackTime)
            return false;

        if (!CanAttack())
            return false;

        StartCoroutine(FanAttackCoroutine());
        return true;
    }

    private IEnumerator FanAttackCoroutine()
    {
        isAttacking = true;

        Debug.Log("精英敌人开始蓄力扇形攻击！", this);

        // 蓄力期间暂停移动
        EnemyMovement movement = GetComponent<EnemyMovement>();

        if (movement != null)
            movement.StopMoving();

        // 等待蓄力结束
        yield return new WaitForSeconds(chargeDuration);

        if (player != null)
            FireFanBullets();

        nextAttackTime = Time.time + attackCooldown;
        isAttacking = false;

        Debug.Log("精英敌人完成扇形攻击！", this);
    }

    private void FireFanBullets()
    {
        Vector3 direction = player.position - firePoint.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();

        // 以玩家方向为中心，均匀分布子弹
        float startAngle = -spreadAngle * 0.5f;

        for (int i = 0; i < bulletCount; i++)
        {
            float angle;

            if (bulletCount <= 1)
            {
                angle = 0f;
            }
            else
            {
                angle = startAngle +
                    spreadAngle * i / (bulletCount - 1);
            }

            Vector3 bulletDirection =
                Quaternion.Euler(0f, angle, 0f) * direction;

            GameObject bullet = Instantiate(
                bulletPrefab,
                firePoint.position,
                Quaternion.LookRotation(bulletDirection)
            );

            EnemyBullet enemyBullet =
                bullet.GetComponent<EnemyBullet>();

            if (enemyBullet == null)
            {
                Debug.LogError(
                    "EliteFanAttack：EnemyBullet Prefab 缺少 EnemyBullet 脚本！"
                );

                Destroy(bullet);
                continue;
            }

            enemyBullet.Initialize(
                bulletDirection,
                bulletDamage,
                bulletSpeed,
                transform
            );
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
