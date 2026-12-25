
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    // 摄像机需要跟随的目标
    public Transform target;

    // 摄像机相对于玩家的位置偏移
    private Vector3 offset;
    private Vector3 followPosition;
    private float shakeRemaining;
    private float shakeDuration;
    private float shakeStrength;

    // 摄像机跟随的平滑程度
    public float smoothSpeed = 5f;

    void Start()
    {
        followPosition = transform.position;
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
        followPosition = Vector3.Lerp(
            followPosition,
            desiredPosition,
            smoothSpeed * Time.deltaTime
        );

        Vector3 shakeOffset = Vector3.zero;
        if (shakeRemaining > 0f)
        {
            float strength = shakeStrength * (shakeRemaining / shakeDuration);
            Vector2 jitter = Random.insideUnitCircle * strength;
            shakeOffset = transform.right * jitter.x + transform.up * jitter.y;
            shakeRemaining = Mathf.Max(0f, shakeRemaining - Time.deltaTime);
        }
        transform.position = followPosition + shakeOffset;
    }

    public void Shake(float duration, float strength)
    {
        if (duration <= 0f || strength <= 0f)
            return;

        shakeDuration = duration;
        shakeRemaining = duration;
        shakeStrength = strength;
    }
}
