using UnityEngine;

public class JumpState : PlayerStateBase
{
    public JumpState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        Player.SetMovementSpread(Player.airSpread);//设置准星扩散

        Player.verticalVelocity = Mathf.Sqrt(Player.jumpHeight * -2f * Player.gravity);
        Player.PlayPlayersfxSound(Player.jumpSound);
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

        Player.verticalVelocity += Player.gravity * Time.deltaTime;//累加重力
        if (Player.moveDirection.sqrMagnitude > Player.eps)//如果有输入，当非待机起跳时，空中保持原速度移动直到停止输入
        {
            if (Player.moveSpeed < Player.eps) Player.moveSpeed = Player.walkSpeed;//待机起跳，但空中有输入，以行走速度移动
        }
        else
        {
            Player.moveSpeed = 0f;
        }
    }
    public override void OnExit()
    {
        Player.SetMovementSpread(0f);//将玩家移动造成的准星扩散归零
    }
}
