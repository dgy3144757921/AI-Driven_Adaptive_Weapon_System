using UnityEngine;

public class IdleState : PlayerStateBase
{
    public IdleState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        Player.SetMovementSpread(0f);//将玩家移动造成的准星扩散归零
        Player.moveSpeed = 0f;
    }
    public override void OnUpdate()
    {
        if (Player.vState == VerticalState.fall)//切换下落
        {
            Player.StateMachine.ChangeState(Player.FallState);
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

        if (Player.hState == HorizontalState.crouch)//切换下蹲
        {
            Player.StateMachine.ChangeState(Player.CrouchState);
            return;
        }
    }
    public override void OnExit()
    {
        
    }
}
