
using UnityEngine;

public class PortalArrowIndicator : MonoBehaviour
{
    [Header("引用")]
    public Transform player;
    public DungeonPointGenerator dungeonPointGenerator;
    public Transform arrow;

    [Header("箭头设置")]
    public float height = 1.8f;
    public float rotationOffset = 0f;
    public bool hideWhenNoExit = true;

    private void Start()
    {
        // 自动获取 Player
        if (player == null)
            player = transform;

        // 自动获取玩家身上的箭头
        if (arrow == null)
        {
            Transform arrowTransform =
                player.Find("PortalArrow");

            if (arrowTransform != null)
                arrow = arrowTransform;
        }

        if (arrow == null)
        {
            Debug.LogError(
                "PortalArrowIndicator：没有找到 PortalArrow！",
                this
            );

            enabled = false;
            return;
        }

        // 箭头初始隐藏
        arrow.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (player == null ||
            dungeonPointGenerator == null ||
            arrow == null)
        {
            return;
        }

        // 当前没有传送门
        if (!dungeonPointGenerator.HasExit)
        {
            if (hideWhenNoExit)
                arrow.gameObject.SetActive(false);

            return;
        }

        // 传送门存在，显示箭头
        if (!arrow.gameObject.activeSelf)
            arrow.gameObject.SetActive(true);

        // 计算玩家到传送门的方向
        Vector3 direction =
            dungeonPointGenerator.ExitWorldPosition -
            player.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        // 箭头位置保持在玩家上方
        arrow.position =
            player.position + Vector3.up * height;

        // 箭头指向传送门
        Quaternion targetRotation =
            Quaternion.LookRotation(direction.normalized);

        arrow.rotation =
            targetRotation *
            Quaternion.Euler(0f, rotationOffset, 0f);
    }

    // 显示箭头
    public void ShowArrow()
    {
        if (arrow != null)
            arrow.gameObject.SetActive(true);
    }

    // 隐藏箭头
    public void HideArrow()
    {
        if (arrow != null)
            arrow.gameObject.SetActive(false);
    }
}
