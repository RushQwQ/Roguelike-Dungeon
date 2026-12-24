
using System.Collections.Generic;
using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    [Header("强化卡资源")]
    public List<UpgradeCard> allUpgradeCards =
        new List<UpgradeCard>();

    [Header("玩家引用")]
    public PlayerFire playerFire;
    public PlayerHealth playerHealth;
    public PlayerMovement playerMovement;

    [Header("当前三张候选卡")]
    public List<UpgradeCard> currentChoices =
        new List<UpgradeCard>();

    // 已获得的卡牌及其叠加层数
    private Dictionary<string, int> cardStacks =
        new Dictionary<string, int>();

    // 已获得的唯一卡
    private HashSet<string> uniqueCards =
        new HashSet<string>();

    // 随机抽取三张卡
    public void DrawThreeCards()
    {
        currentChoices.Clear();

        List<UpgradeCard> availableCards =
            new List<UpgradeCard>();

        foreach (UpgradeCard card in allUpgradeCards)
        {
            if (card == null)
                continue;

            int currentStacks = 0;

            if (cardStacks.ContainsKey(card.cardId))
            {
                currentStacks = cardStacks[card.cardId];
            }

            // 已达到最大层数，不再进入候选池
            if (card.maxStacks > 0 && currentStacks >= card.maxStacks)
                continue;

            // 已获得的唯一卡，不再进入候选池
            if (card.isUnique &&
                uniqueCards.Contains(card.cardId))
                continue;

            availableCards.Add(card);
        }

        int drawCount = Mathf.Min(3, availableCards.Count);

        for (int i = 0; i < drawCount; i++)
        {
            int randomIndex = Random.Range(
                0,
                availableCards.Count
            );

            currentChoices.Add(availableCards[randomIndex]);

            availableCards.RemoveAt(randomIndex);
        }

        Debug.Log("本次抽取到 " + currentChoices.Count + " 张强化卡：");

        foreach (UpgradeCard card in currentChoices)
        {
            Debug.Log(card.cardName + "：" + card.description);
        }
    }

    // 选择并应用强化卡
    public void SelectUpgrade(UpgradeCard card)
    {
        if (card == null)
        {
            Debug.LogError("选择的强化卡为空！");
            return;
        }

        if (!currentChoices.Contains(card))
        {
            Debug.LogWarning("该强化卡不在当前候选列表中！");
            return;
        }

        int currentStacks = 0;

        if (cardStacks.ContainsKey(card.cardId))
        {
            currentStacks = cardStacks[card.cardId];
        }

        if (card.maxStacks > 0 && currentStacks >= card.maxStacks)
        {
            Debug.LogWarning("该强化卡已经达到最大叠加层数！");
            return;
        }

        if (card.isUnique && uniqueCards.Contains(card.cardId))
        {
            Debug.LogWarning("该强化卡只能获得一次！");
            return;
        }

        if (!ApplyEffect(card))
        {
            Debug.LogWarning("强化效果应用失败，不记录本次强化！");
            return;
        }

        currentStacks++;

        cardStacks[card.cardId] = currentStacks;

        if (card.isUnique)
        {
            uniqueCards.Add(card.cardId);
        }

        Debug.Log(
            "获得强化：" + card.cardName +
            "，当前层数：" + currentStacks
        );

        currentChoices.Clear();
    }

    // 应用强化效果

    private bool ApplyEffect(UpgradeCard card)
    {
        switch (card.effectType)
        {
            case UpgradeEffectType.BulletDamage:

                if (playerFire == null)
                {
                    Debug.LogError("没有设置 PlayerFire 引用！");
                    return false;
                }

                playerFire.bonusBulletDamage += card.effectValue;

                Debug.Log("子弹伤害增加：" + card.effectValue);
                return true;

            case UpgradeEffectType.FireRate:

                if (playerFire == null)
                {
                    Debug.LogError("没有设置 PlayerFire 引用！");
                    return false;
                }

                playerFire.fireRate += card.effectValue;

                Debug.Log("射击速度增加：" + card.effectValue);
                return true;

            case UpgradeEffectType.MagazineCapacity:
            case UpgradeEffectType.ReloadSpeed:
            case UpgradeEffectType.BulletPenetration:
                if (playerFire == null)
                {
                    Debug.LogError("没有设置 PlayerFire 引用！");
                    return false;
                }

                if (card.effectType == UpgradeEffectType.MagazineCapacity)
                    playerFire.AddMagazineCapacityBonus(card.effectValue);
                else if (card.effectType == UpgradeEffectType.ReloadSpeed)
                    playerFire.AddReloadSpeedBonus(card.effectValue);
                else
                    playerFire.AddBulletPenetration(Mathf.RoundToInt(card.effectValue));
                return true;

            case UpgradeEffectType.MoveSpeed:

                if (playerMovement == null)
                {
                    Debug.LogError("没有设置 PlayerMovement 引用！");
                    return false;
                }

                playerMovement.bonusMoveSpeed += card.effectValue;

                Debug.Log(
                    "玩家移动速度增加：" + card.effectValue
                );

                return true;
                
            case UpgradeEffectType.MaxHealth:

                if (playerHealth == null)
                {
                    Debug.LogError("没有设置 PlayerHealth 引用！");
                    return false;
                }

                playerHealth.IncreaseMaxHealth(card.effectValue);
                return true;

            case UpgradeEffectType.Heal:

                if (playerHealth == null)
                {
                    Debug.LogError("没有设置 PlayerHealth 引用！");
                    return false;
                }

                playerHealth.Heal(card.effectValue);
                return true;

            default:

                Debug.LogWarning(
                    "该强化效果暂未实现：" + card.effectType
                );
                return false;
        }
    }


    // 测试抽取
    [ContextMenu("测试抽取三张强化卡")]
    private void TestDrawThreeCards()
    {
        DrawThreeCards();
    }

    // 测试选择第一张候选卡
    [ContextMenu("测试选择第一张强化卡")]
    private void TestSelectFirstCard()
    {
        if (currentChoices.Count == 0)
        {
            Debug.LogWarning("请先抽取强化卡！");
            return;
        }

        SelectUpgrade(currentChoices[0]);
    }
}
