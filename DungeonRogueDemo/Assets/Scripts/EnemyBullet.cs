
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class EnemyBullet : MonoBehaviour
{
    [Header("子弹设置")]
    public float damage = 10f;
    public float speed = 12f;
    public float lifeTime = 5f;

    private Rigidbody rb;
    private bool hasHit = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    public void Initialize(
        Vector3 direction,
        float bulletDamage,
        float bulletSpeed,
        Transform owner)
    {
        damage = bulletDamage;
        speed = bulletSpeed;

        // 忽略发射者自身及其子物体的碰撞体
        if (owner != null)
        {
            Collider[] ownerColliders =
                owner.GetComponentsInChildren<Collider>();

            Collider[] bulletColliders =
                GetComponentsInChildren<Collider>();

            foreach (Collider ownerCollider in ownerColliders)
            {
                foreach (Collider bulletCollider in bulletColliders)
                {
                    if (ownerCollider != null && bulletCollider != null)
                    {
                        Physics.IgnoreCollision(
                            ownerCollider,
                            bulletCollider
                        );
                    }
                }
            }
        }

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            rb.linearVelocity = direction.normalized * speed;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit)
            return;

        // 子弹碰到玩家
        PlayerHealth playerHealth =
            collision.collider.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            hasHit = true;
            playerHealth.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        // 碰到其他敌人时不造成伤害，也不消失
        EnemyHealth enemyHealth =
            collision.collider.GetComponentInParent<EnemyHealth>();

        if (enemyHealth != null)
            return;

        // 碰到墙壁等其他障碍物时消失
        hasHit = true;
        Destroy(gameObject);
    }
}
