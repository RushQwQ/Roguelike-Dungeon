
using UnityEngine;

// 武器类型
public enum WeaponType
{
    Pistol,
    SMG,
    Shotgun,
    EnergyRifle
}

// 武器数据
[CreateAssetMenu(
    fileName = "NewWeapon",
    menuName = "Roguelike/Weapon Data"
)]
public class WeaponData : ScriptableObject
{
    [Header("基本信息")]
    public string weaponId;
    public string weaponName;
    [TextArea(2, 4)]
    public string description;

    [Header("武器类型")]
    public WeaponType weaponType;

    [Header("射击配置")]
    public GameObject bulletPrefab;

    public float damage = 10f;

    public float fireRate = 4f;

    [Header("弹丸配置")]
    public int magazineSize = 12;

    public float reloadTime = 1.5f;

    [Tooltip("Projectile range in Unity world units.")]
    [Min(0f)] public float projectileRange = 60f;

    public int pelletCount = 1;

    public float spreadAngle = 0f;

    [Tooltip("Seconds of continuous trigger hold required to reach spreadAngle.")]
    public float spreadGrowthDuration = 0f;

    [Tooltip("Additional enemies this projectile can pass through after its first hit.")]
    public int penetrationCount = 0;
}
