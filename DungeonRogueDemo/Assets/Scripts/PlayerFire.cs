
using UnityEngine;

public class PlayerFire : MonoBehaviour
{
    [Header("当前武器")]
    public WeaponData currentWeapon;

    [Header("子弹预制体")]
    // 保留原字段，兼容旧版设置
    public GameObject bulletPrefab;

    [Header("射击位置")]
    public Transform firePoint;

    [Header("射击参数")]
    // 保留公开字段，兼容原有强化卡系统
    public float fireRate = 4f;

    // 强化卡提供的额外伤害
    public float bonusBulletDamage = 0f;

    private float nextFireTime = 0f;

    private void Update()
    {
        if (Input.GetMouseButton(0))
        {
            if (fireRate > 0f && Time.time >= nextFireTime)
            {
                Shoot();

                nextFireTime = Time.time + 1f / fireRate;
            }
        }
    }

    // 装备武器
    public void EquipWeapon(WeaponData weapon)
    {
        if (weapon == null)
        {
            Debug.LogError("PlayerFire：装备的武器数据为空！");
            return;
        }

        if (weapon.bulletPrefab == null)
        {
            Debug.LogError("PlayerFire：武器 " + weapon.weaponName +
                           " 没有设置 Bullet Prefab！");
            return;
        }

        currentWeapon = weapon;

        bulletPrefab = weapon.bulletPrefab;

        // 设置武器基础射速
        // 后续强化卡仍然可以直接增加 fireRate
        fireRate = weapon.fireRate;

        // 装备新武器后重置射击计时
        nextFireTime = 0f;

        Debug.Log("当前装备武器：" + weapon.weaponName);
    }

    // 发射子弹
    private void Shoot()
    {
        if (bulletPrefab == null || firePoint == null)
        {
            Debug.LogError("PlayerFire：请设置 Bullet Prefab 和 Fire Point！");
            return;
        }

        int pelletCount = 1;
        float spreadAngle = 0f;
        float damage = 10f;

        // 如果已经装备武器，读取武器数据
        if (currentWeapon != null)
        {
            pelletCount = Mathf.Max(1, currentWeapon.pelletCount);
            spreadAngle = currentWeapon.spreadAngle;
            damage = currentWeapon.damage;
        }

        // 计算强化后的最终伤害
        damage += bonusBulletDamage;

        // 发射多枚弹丸
        for (int i = 0; i < pelletCount; i++)
        {
            float angle = 0f;

            // 多弹丸采用均匀扇形分布
            if (pelletCount > 1)
            {
                float t = (float)i / (pelletCount - 1);

                angle = Mathf.Lerp(
                    -spreadAngle / 2f,
                    spreadAngle / 2f,
                    t
                );
            }

            // 绕Y轴旋转，形成水平方向的扇形
            Quaternion bulletRotation =
                Quaternion.AngleAxis(angle, Vector3.up)
                * firePoint.rotation;

            GameObject bulletObject = Instantiate(
                bulletPrefab,
                firePoint.position,
                bulletRotation
            );

            Bullet bullet = bulletObject.GetComponent<Bullet>();

            if (bullet != null)
            {
                // 直接设置最终伤害，避免继承Prefab默认伤害
                bullet.damage = damage;
            }
            else
            {
                Debug.LogError("子弹预制体上没有找到 Bullet 组件！");
            }
        }
    }
}
