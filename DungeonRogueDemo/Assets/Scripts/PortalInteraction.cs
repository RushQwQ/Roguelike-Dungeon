
using UnityEngine;

public class PortalInteraction : MonoBehaviour
{
    [Header("交互设置")]
    public KeyCode interactionKey = KeyCode.E;

    [Header("地图重生成管理器")]
    public DungeonRegenerationManager regenerationManager;

    private bool playerInRange = false;
    private bool hasInteracted = false;

    private PortalArrowIndicator arrowIndicator;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;

            // 获取玩家身上的方向箭头
            arrowIndicator =
                other.GetComponent<PortalArrowIndicator>();

            Debug.Log("进入传送门范围，按 E 键进入下一层地牢！");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;

            Debug.Log("离开传送门范围。");
        }
    }

    private void Update()
    {
        if (playerInRange &&
            !hasInteracted &&
            Input.GetKeyDown(interactionKey))
        {
            Interact();
        }
    }

    private void Interact()
    {
        if (regenerationManager == null)
        {
            Debug.LogError(
                "PortalInteraction 没有配置 DungeonRegenerationManager！"
            );
            return;
        }

        if (regenerationManager.IsRegenerating)
        {
            Debug.LogWarning("地牢正在生成，请稍候！");
            return;
        }

        hasInteracted = true;

        // 成功交互后立即隐藏方向箭头
        if (arrowIndicator != null)
        {
            arrowIndicator.HideArrow();
        }

        Debug.Log("传送门交互成功，开始进入下一层地牢！");

        regenerationManager.RegenerateDungeon();
    }
}
