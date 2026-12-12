
using UnityEngine;

public class PlayerAim : MonoBehaviour
{
    private Camera mainCamera;

    void Start()
    {
        // 获取场景中的主摄像机
        mainCamera = Camera.main;

        if (mainCamera == null)
        {
            Debug.LogError("没有找到 Main Camera！");
        }
    }

    void Update()
    {
        if (mainCamera == null)
            return;

        // 从摄像机向鼠标所在屏幕位置发射射线
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

        // 创建一个与地面平行的瞄准平面
        Plane aimPlane = new Plane(
            Vector3.up,
            new Vector3(0f, transform.position.y, 0f)
        );

        // 判断射线是否与瞄准平面相交
        if (aimPlane.Raycast(ray, out float distance))
        {
            Vector3 targetPoint = ray.GetPoint(distance);

            // 计算玩家指向鼠标的方向
            Vector3 direction = targetPoint - transform.position;
            direction.y = 0f;

            // 避免鼠标恰好位于玩家中心时产生异常旋转
            if (direction.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }
    }
}
