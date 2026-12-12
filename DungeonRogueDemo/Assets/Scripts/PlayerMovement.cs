
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("移动设置")]
    public float moveSpeed = 5f;

    [Header("强化属性")]
    public float bonusMoveSpeed = 0f;

    private Rigidbody rb;
    private Vector3 moveDirection;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        // 获取键盘输入
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        // 组合移动方向
        moveDirection = new Vector3(horizontal, 0f, vertical);

        // 防止斜向移动速度更快
        moveDirection = moveDirection.normalized;
    }

    private void FixedUpdate()
    {
        // 基础移动速度 + 强化增加的速度
        float finalMoveSpeed = moveSpeed + bonusMoveSpeed;

        // 使用 Rigidbody 进行物理移动
        Vector3 velocity = moveDirection * finalMoveSpeed;

        rb.linearVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );
    }
}
