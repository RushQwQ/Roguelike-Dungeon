
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("主菜单引用")]
    public GameObject mainMenuPanel;
    public Button startGameButton;

    [Header("武器选择")]
    public WeaponData[] availableWeapons;
    public Button[] weaponButtons;

    public TMP_Text weaponNameText;
    public TMP_Text weaponDescriptionText;

    [Header("游戏管理")]
    public DungeonRegenerationManager dungeonRegenerationManager;
    public PlayerFire playerFire;

    [Header("按钮颜色")]
    public Color selectedColor = new Color(0.25f, 0.55f, 0.9f, 1f);
    public Color normalColor = new Color(0.3f, 0.3f, 0.3f, 1f);

    // 当前选中的武器
    private WeaponData selectedWeapon;

    private void Start()
    {
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // 绑定开始游戏按钮
        if (startGameButton != null)
        {
            startGameButton.onClick.AddListener(StartGame);
        }
        else
        {
            Debug.LogError("MainMenuController：没有设置开始游戏按钮！");
        }

        // 绑定四种武器按钮
        if (availableWeapons == null || weaponButtons == null)
        {
            Debug.LogError("MainMenuController：武器数组没有设置！");
            return;
        }

        if (availableWeapons.Length != weaponButtons.Length)
        {
            Debug.LogError("武器数据数量与武器按钮数量不一致！");
            return;
        }

        for (int i = 0; i < weaponButtons.Length; i++)
        {
            int index = i;

            if (weaponButtons[i] == null)
            {
                Debug.LogError("第 " + i + " 个武器按钮没有设置！");
                continue;
            }

            weaponButtons[i].onClick.AddListener(
                () => SelectWeapon(index)
            );

            // 自动设置按钮上的武器名称
            TMP_Text buttonText =
                weaponButtons[i].GetComponentInChildren<TMP_Text>();

            if (buttonText != null && availableWeapons[i] != null)
            {
                buttonText.text = availableWeapons[i].weaponName;
            }
        }

        // 默认选中第一把武器
        if (availableWeapons.Length > 0)
        {
            SelectWeapon(0);
        }
    }

    // 选择武器
    public void SelectWeapon(int index)
    {
        if (availableWeapons == null ||
            index < 0 ||
            index >= availableWeapons.Length)
        {
            Debug.LogError("武器选择索引无效！");
            return;
        }

        WeaponData weapon = availableWeapons[index];

        if (weapon == null)
        {
            Debug.LogError("当前武器数据为空！");
            return;
        }

        selectedWeapon = weapon;

        // 更新武器名称
        if (weaponNameText != null)
        {
            weaponNameText.text = weapon.weaponName;
        }

        // 更新武器介绍
        if (weaponDescriptionText != null)
        {
            weaponDescriptionText.text = weapon.description;
        }

        // 更新按钮选中颜色
        for (int i = 0; i < weaponButtons.Length; i++)
        {
            if (weaponButtons[i] == null)
                continue;

            Image buttonImage =
                weaponButtons[i].GetComponent<Image>();

            if (buttonImage != null)
            {
                buttonImage.color =
                    (i == index) ? selectedColor : normalColor;
            }
        }

        Debug.Log("已选择武器：" + selectedWeapon.weaponName);
    }

    // 开始游戏
    public void StartGame()
    {
        if (dungeonRegenerationManager == null)
        {
            Debug.LogError("没有设置 DungeonRegenerationManager！");
            return;
        }

        if (playerFire == null)
        {
            Debug.LogError("没有设置 PlayerFire！");
            return;
        }

        if (selectedWeapon == null)
        {
            Debug.LogError("请先选择一把武器！");
            return;
        }

        // 将选中的武器装备给玩家
        playerFire.EquipWeapon(selectedWeapon);

        // 隐藏主菜单
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // 启动第一波
        dungeonRegenerationManager.StartGame();

        Debug.Log("游戏开始，当前武器：" + selectedWeapon.weaponName);
    }

    private void OnDestroy()
    {
        if (startGameButton != null)
            startGameButton.onClick.RemoveListener(StartGame);

        if (weaponButtons != null)
        {
            for (int i = 0; i < weaponButtons.Length; i++)
            {
                if (weaponButtons[i] != null)
                    weaponButtons[i].onClick.RemoveAllListeners();
            }
        }
    }
}
