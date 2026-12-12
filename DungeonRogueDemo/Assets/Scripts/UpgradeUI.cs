
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UpgradeUI : MonoBehaviour
{
    [Header("引用")]
    public UpgradeManager upgradeManager;
    public GameObject upgradePanel;
    public WaveManager waveManager;

    [Header("三个强化卡按钮")]
    public Button[] cardButtons;

    [Header("按钮文字")]
    public TMP_Text[] cardTexts;

    private void Start()
    {
        if (upgradePanel != null)
        {
            upgradePanel.SetActive(false);
        }
    }

    // 显示三张强化卡
    public void ShowUpgradePanel()
    {
        if (upgradeManager == null || upgradePanel == null)
        {
            Debug.LogError("UpgradeUI：请检查引用！");
            return;
        }

        upgradeManager.DrawThreeCards();

        List<UpgradeCard> choices = upgradeManager.currentChoices;

        if (choices == null || choices.Count == 0)
        {
            Debug.LogError("UpgradeUI：没有可供选择的强化卡！");
            return;
        }

        upgradePanel.SetActive(true);

        // 暂停游戏
        Time.timeScale = 0f;

        for (int i = 0; i < cardButtons.Length; i++)
        {
            if (i < choices.Count)
            {
                UpgradeCard card = choices[i];

                cardButtons[i].gameObject.SetActive(true);

                cardTexts[i].text =
                    card.cardName + "\n\n" + card.description;

                cardButtons[i].onClick.RemoveAllListeners();

                cardButtons[i].onClick.AddListener(
                    () => SelectCard(card)
                );
            }
            else
            {
                cardButtons[i].gameObject.SetActive(false);
            }
        }
    }

    // 选择强化卡
    private void SelectCard(UpgradeCard card)
    {
        if (upgradeManager == null) return;

        // 应用强化效果
        upgradeManager.SelectUpgrade(card);

        // 关闭强化界面
        upgradePanel.SetActive(false);

        // 恢复游戏
        Time.timeScale = 1f;

        Debug.Log("玩家选择强化卡：" + card.cardName);

        // 通知 WaveManager：强化选择已经完成
        if (waveManager != null)
        {
            waveManager.OnUpgradeSelected();
        }
    }

    // 独立测试：通过 Inspector 菜单打开强化卡界面
    [ContextMenu("测试显示强化卡界面")]
    private void TestShowUpgradePanel()
    {
        ShowUpgradePanel();
    }
}
