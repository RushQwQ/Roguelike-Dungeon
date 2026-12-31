using UnityEngine;

public class PlayerFire : MonoBehaviour
{
    [Header("当前武器")]
    public WeaponData currentWeapon;

    [Header("子弹预制体")]
    public GameObject bulletPrefab;

    [Header("射击位置")]
    public Transform firePoint;

    [Header("射击参数")]
    public float fireRate = 4f;
    public float bonusBulletDamage = 0f;

    [Header("弹药状态（只读显示）")]
    [SerializeField] private int currentAmmo;
    [SerializeField] private bool isReloading;

    private float nextFireTime;
    private float reloadFinishTime;
    private float continuousFireStartTime = -1f;

    private float magazineCapacityBonus;
    private float reloadSpeedBonus;
    private int bulletPenetrationBonus;

    public int CurrentAmmo => currentAmmo;
    public int MagazineSize => currentWeapon != null
        ? Mathf.Max(1, Mathf.FloorToInt(currentWeapon.magazineSize * (1f + magazineCapacityBonus) + 0.5f))
        : 0;
    public float ReloadDuration => currentWeapon != null
        ? Mathf.Max(0f, currentWeapon.reloadTime) / (1f + reloadSpeedBonus)
        : 0f;

    public void AddMagazineCapacityBonus(float amount)
    {
        magazineCapacityBonus += Mathf.Max(0f, amount);
    }

    public void AddReloadSpeedBonus(float amount)
    {
        reloadSpeedBonus += Mathf.Max(0f, amount);
    }

    public void AddBulletPenetration(int amount)
    {
        bulletPenetrationBonus = Mathf.Clamp(bulletPenetrationBonus + Mathf.Max(0, amount), 0, 3);
    }
    public bool IsReloading => isReloading;

    public float EstimatedSustainedDps
    {
        get
        {
            if (currentWeapon == null || fireRate <= 0f)
                return 0f;

            int magazine = MagazineSize;
            int pellets = Mathf.Max(1, currentWeapon.pelletCount);
            float cycleSeconds = (magazine - 1f) / fireRate + ReloadDuration;
            float magazineDamage = (currentWeapon.damage + bonusBulletDamage) * pellets * magazine;
            return cycleSeconds > 0f ? magazineDamage / cycleSeconds : 0f;
        }
    }

    private void Update()
    {
        bool fireInputHeld = Input.GetMouseButton(0);
        if (!fireInputHeld)
            continuousFireStartTime = -1f;
        else if (continuousFireStartTime < 0f)
            continuousFireStartTime = Time.time;

        if (isReloading)
        {
            if (Time.time >= reloadFinishTime)
            {
                currentAmmo = MagazineSize;
                isReloading = false;
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            BeginReload();
            return;
        }

        if (Input.GetMouseButton(0) && fireRate > 0f && Time.time >= nextFireTime)
        {
            if (currentAmmo <= 0)
            {
                BeginReload();
                return;
            }

            if (Shoot())
            {
                currentAmmo--;
                nextFireTime = Time.time + 1f / fireRate;
                if (currentAmmo == 0) BeginReload();
            }
        }
    }

    public void EquipWeapon(WeaponData weapon)
    {
        if (weapon == null)
        {
            Debug.LogError("PlayerFire: weapon data is null.");
            return;
        }
        if (weapon.bulletPrefab == null)
        {
            Debug.LogError("PlayerFire: missing bullet prefab on " + weapon.weaponName);
            return;
        }

        currentWeapon = weapon;
        bulletPrefab = weapon.bulletPrefab;
        fireRate = weapon.fireRate;
        currentAmmo = MagazineSize;
        isReloading = false;
        reloadFinishTime = 0f;
        nextFireTime = 0f;
        continuousFireStartTime = -1f;
        Debug.Log("Equipped weapon: " + weapon.weaponName);
    }

    public void BeginReload()
    {
        if (currentWeapon == null || isReloading || currentAmmo >= MagazineSize)
            return;

        isReloading = true;
        reloadFinishTime = Time.time + ReloadDuration;
    }

    private bool Shoot()
    {
        if (bulletPrefab == null || firePoint == null)
        {
            Debug.LogError("PlayerFire: assign Bullet Prefab and Fire Point.");
            return false;
        }

        int pelletCount = currentWeapon != null ? Mathf.Max(1, currentWeapon.pelletCount) : 1;
        float spreadAngle = currentWeapon != null ? currentWeapon.spreadAngle : 0f;
        if (currentWeapon != null && currentWeapon.spreadGrowthDuration > 0f)
        {
            float heldDuration = continuousFireStartTime >= 0f
                ? Time.time - continuousFireStartTime
                : 0f;
            float growth = Mathf.Clamp01(heldDuration / currentWeapon.spreadGrowthDuration);
            spreadAngle *= growth;
        }

        float damage = (currentWeapon != null ? currentWeapon.damage : 10f) + bonusBulletDamage;

        for (int i = 0; i < pelletCount; i++)
        {
            float angle;
            if (pelletCount > 1)
                angle = Mathf.Lerp(-spreadAngle / 2f, spreadAngle / 2f, (float)i / (pelletCount - 1));
            else
                angle = Random.Range(-spreadAngle / 2f, spreadAngle / 2f);
            Quaternion rotation = Quaternion.AngleAxis(angle, Vector3.up) * firePoint.rotation;
            GameObject bulletObject = Instantiate(bulletPrefab, firePoint.position, rotation);
            Bullet bullet = bulletObject.GetComponent<Bullet>();
            if (bullet != null)
            {
                bullet.damage = damage;
                bullet.maxRange = currentWeapon != null ? currentWeapon.projectileRange : 60f;
                int weaponPenetration = currentWeapon != null
                    ? Mathf.Max(0, currentWeapon.penetrationCount)
                    : 0;
                bullet.penetrationCount = weaponPenetration + bulletPenetrationBonus;
            }
            else Debug.LogError("Bullet prefab has no Bullet component.");
        }
        return true;
    }
}
