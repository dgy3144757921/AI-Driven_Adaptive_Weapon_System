using UnityEngine;

public class IdleState : PlayerStateBase
{
    public IdleState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        Player.moveSpeed = 0f;
    }
    public override void OnUpdate()
    {
        if (Player.vState == VerticalState.fall)//ÇÐ»»ÏÂÂä
        {
            Player.StateMachine.ChangeState(Player.FallState);
            return;
        }

        if (Player.hState == HorizontalState.walk)//ÇÐ»»ÐÐ×ß
        {
            Player.StateMachine.ChangeState(Player.WalkState);
            return;
        }

        if (Player.hState == HorizontalState.run)//ÇÐ»»±¼ÅÜ 
        {
            Player.StateMachine.ChangeState(Player.RunState);
            return;
        }

        if (Player.hState == HorizontalState.crouch)//ÇÐ»»ÏÂ¶×
        {
            Player.StateMachine.ChangeState(Player.CrouchState);
            return;
        }
    }
    public override void OnExit()
    {
        
    }
}
