using UnityEngine;

/// <summary>
/// 角色控制器
/// </summary>
public class PlayerController : MonoBehaviour
{
    private CharacterController characterController;

    private Vector3 moveDirection;
    private float gravity = -9.8f;
    private float moveSpeed;

    [Header("玩家属性")]
    [Tooltip("行走速度")]public float walkSpeed = 4f;
    [Tooltip("奔跑速度")] public float runSpeed = 6f;
    [Tooltip("下蹲行走速度")] public float crouchSpeed = 2f;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        //获取相机视角的正方向和右向
        Vector3 forward = Camera.main.transform.forward;
        Vector3 right = Camera.main.transform.right;

        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();
       
        //获取输入
        float v = Input.GetAxisRaw("Vertical");
        float h = Input.GetAxisRaw("Horizontal");
        moveDirection = forward * v + right * h;
        moveDirection.Normalize();

        //旋转


        //移动
        moveSpeed = walkSpeed;
        Moving(moveDirection, moveSpeed);
    }

    /// <summary>
    /// 角色移动
    /// </summary>
    /// <param name="direction">归一化方向</param>
    /// <param name="speed">移动速度</param>
    public void Moving(Vector3 direction,float speed)
    {
        //竖直方向受力
        float verticalVelocity = characterController.isGrounded ? -2f : gravity;
        //将重力和输入方向合并到一次Move中
        Vector3 motion = direction * speed * Time.deltaTime + Vector3.up * verticalVelocity * Time.deltaTime;
        characterController.Move(motion);
    }
}
