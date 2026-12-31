using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Bullet : MonoBehaviour
{
    public float speed = 20f;
    public float damage = 10f;
    public float lifeTime = 3f;
    public float maxRange = 60f;
    public int penetrationCount;

    private Rigidbody rb;
    private bool hasPenetrated;
    private bool spent;
    private readonly HashSet<EnemyHealth> hitEnemies = new HashSet<EnemyHealth>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // 命中由触发事件处理，避免物理碰撞改变飞行方向。
        foreach (Collider bulletCollider in GetComponentsInChildren<Collider>())
            bulletCollider.isTrigger = true;
    }

    private void Start()
    {
        rb.linearVelocity = transform.forward * speed;
        float rangeLifetime = speed > 0f ? Mathf.Max(0f, maxRange) / speed : lifeTime;
        Destroy(gameObject, Mathf.Min(Mathf.Max(0f, lifeTime), rangeLifetime));
    }

    private void OnTriggerEnter(Collider other)
    {
        if (spent)
            return;

        EnemyHealth enemyHealth = other.GetComponentInParent<EnemyHealth>();
        if (enemyHealth != null)
        {
            if (!hitEnemies.Add(enemyHealth))
                return;

            enemyHealth.TakeDamage(damage);
            if (penetrationCount > 0)
            {
                if (!hasPenetrated)
                {
                    damage *= 0.5f;
                    hasPenetrated = true;
                }
                penetrationCount--;
                return;
            }
        }

        // 普通触发区域不阻挡子弹，墙壁等实体仍会使其消失。
        if (enemyHealth != null || !other.isTrigger)
        {
            spent = true;
            Destroy(gameObject);
        }
    }
}
