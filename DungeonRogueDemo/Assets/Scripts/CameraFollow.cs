
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    // 摄像机需要跟随的目标
    public Transform target;

    // 摄像机相对于玩家的位置偏移
    private Vector3 offset;

    // 摄像机跟随的平滑程度
    public float smoothSpeed = 5f;

    void Start()
    {
        // 计算摄像机与玩家之间的初始位置差
        if (target != null)
        {
            offset = transform.position - target.position;
        }
        else
        {
            Debug.LogError("CameraFollow 没有设置跟随目标！");
        }
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        // 计算摄像机应该到达的位置
        Vector3 desiredPosition = target.position + offset;

        // 平滑移动摄像机
        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            smoothSpeed * Time.deltaTime
        );
    }
}
