using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Bullet : MonoBehaviour
{
    public float speed = 20f;
    public float damage = 10f;
    public float lifeTime = 3f;
    public int penetrationCount;

    private Rigidbody rb;
    private Collider bulletCollider;
    private readonly HashSet<EnemyHealth> hitEnemies = new HashSet<EnemyHealth>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        bulletCollider = GetComponent<Collider>();
    }

    private void Start()
    {
        rb.linearVelocity = transform.forward * speed;
        Destroy(gameObject, lifeTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        EnemyHealth enemyHealth = collision.collider.GetComponentInParent<EnemyHealth>();
        if (enemyHealth != null)
        {
            if (!hitEnemies.Add(enemyHealth))
                return;

            enemyHealth.TakeDamage(damage);
            if (penetrationCount > 0)
            {
                penetrationCount--;
                IgnoreEnemyColliders(enemyHealth);
                return;
            }
        }

        Destroy(gameObject);
    }

    private void IgnoreEnemyColliders(EnemyHealth enemyHealth)
    {
        if (bulletCollider == null)
            return;

        Collider[] enemyColliders = enemyHealth.GetComponentsInChildren<Collider>();
        foreach (Collider enemyCollider in enemyColliders)
        {
            if (enemyCollider != null)
                Physics.IgnoreCollision(bulletCollider, enemyCollider);
        }
    }
}
