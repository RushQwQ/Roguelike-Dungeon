
using UnityEngine;

// 强化卡效果类型
public enum UpgradeEffectType
{
    BulletDamage,   // 子弹伤害
    FireRate,       // 射击速度
    MoveSpeed,      // 玩家移动速度
    MaxHealth,      // 最大生命值
    Heal,           // 恢复生命值
    MagazineCapacity,
    ReloadSpeed,
    BulletPenetration
}

// 强化卡数据
[CreateAssetMenu(
    fileName = "NewUpgradeCard",
    menuName = "Roguelike/Upgrade Card"
)]
public class UpgradeCard : ScriptableObject
{
    [Header("基本信息")]
    public string cardId;
    public string cardName;
    [TextArea(2, 4)]
    public string description;

    [Header("强化效果")]
    public UpgradeEffectType effectType;
    public float effectValue;

    [Header("叠加规则")]
    [Tooltip("0 or less means unlimited stacks.")]
    public int maxStacks = 3;
    public bool isUnique = false;
}
