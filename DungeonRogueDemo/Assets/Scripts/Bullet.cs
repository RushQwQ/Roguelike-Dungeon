
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Bullet : MonoBehaviour
{
    public float speed = 20f;
    public float damage = 10f;
    public float lifeTime = 3f;

    private Rigidbody rb;

    // 防止一颗子弹重复造成伤害
    private bool hasHit = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        rb.linearVelocity = transform.forward * speed;

        Destroy(gameObject, lifeTime);
    }

    void OnCollisionEnter(Collision collision)
    {
        // 已经命中过，就不再处理后续碰撞
        if (hasHit)
        {
            return;
        }

        // 必须在造成伤害之前锁定
        hasHit = true;

        // 从碰撞物体及其父物体中寻找敌人血量组件
        EnemyHealth enemyHealth =
            collision.collider.GetComponentInParent<EnemyHealth>();

        if (enemyHealth != null)
        {
            enemyHealth.TakeDamage(damage);
        }

        // 无论撞到敌人还是其他物体，都销毁子弹
        Destroy(gameObject);
    }
}
