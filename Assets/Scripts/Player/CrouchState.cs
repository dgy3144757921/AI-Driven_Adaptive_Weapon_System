using UnityEngine;

public class CrouchState : PlayerStateBase
{
    public CrouchState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        Player.SetMovementSpread(0f);//将玩家移动造成的准星扩散归零
        Player.moveSpeed = Player.crouchSpeed;
    }
    public override void OnUpdate()
    {
        if (Player.vState == VerticalState.fall)//切换下落
        {
            Player.StateMachine.ChangeState(Player.FallState);
            return;
        }

        if (Player.hState != HorizontalState.crouch && !Player.CanStandUp())
        {
            return;//已经松开下蹲键，但头顶空间不足，继续保持下蹲
        }

        if (Player.hState == HorizontalState.idle)//切换待机
        {
            Player.StateMachine.ChangeState(Player.IdleState);
            return;
        }

        if (Player.hState == HorizontalState.walk)//切换行走
        {
            Player.StateMachine.ChangeState(Player.WalkState);
            return;
        }

        if (Player.hState == HorizontalState.run)//切换奔跑 
        {
            Player.StateMachine.ChangeState(Player.RunState);
            return;
        }
    }
    public override void OnExit()
    {

    }
}
