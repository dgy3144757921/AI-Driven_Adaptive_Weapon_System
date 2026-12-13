using UnityEngine;

public class JumpState : StateBase
{
    public JumpState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        Player.verticalVelocity = Mathf.Sqrt(Player.jumpHeight * -2f * Player.gravity);
    }
    public override void OnUpdate()
    {
        if(Player.vState == VerticalState.fall)//切换下落
        {
            Player.StateMachine.ChangeState(Player.FallState);
            return;
        }

        if (Player.vState == VerticalState.grounded)//落地，按当前水平输入进入对应地面状态
        {
            Player.StateMachine.ChangeState(Player.GroundedState);
            return;
        }

        Player.verticalVelocity += Player.gravity * Time.deltaTime;
        if (Player.moveDirection.sqrMagnitude > Player.eps)
        {
            if (Player.moveSpeed < Player.eps) Player.moveSpeed = Player.walkSpeed;
        }
        else
        {
            Player.moveSpeed = 0f;
        }
    }
    public override void OnExit()
    {
        
    }
}
