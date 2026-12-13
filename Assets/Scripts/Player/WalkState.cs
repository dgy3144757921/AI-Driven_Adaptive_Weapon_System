using UnityEngine;
using UnityEngine.EventSystems;

public class WalkState : StateBase
{
    public WalkState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        Player.moveSpeed = Player.walkSpeed;
    }
    public override void OnUpdate()
    {
        if (Player.vState == VerticalState.fall)//ÇÐ»»ÏÂÂä
        {
            Player.StateMachine.ChangeState(Player.FallState);
            return;
        }

        if (Player.hState == HorizontalState.idle)//ÇÐ»»´ý»ú
        {
            Player.StateMachine.ChangeState(Player.IdleState);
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
