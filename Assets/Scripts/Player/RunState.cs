using UnityEngine;

public class RunState:StateBase
{
    public RunState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        Player.moveSpeed = Player.runSpeed;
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

        if (Player.hState == HorizontalState.walk)//ÇÐ»»ÐÐ×ß
        {
            Player.StateMachine.ChangeState(Player.WalkState);
            return;
        }

        if(Player.hState == HorizontalState.crouch)//ÇÐ»»ÏÂ¶×
        {
            Player.StateMachine.ChangeState(Player.CrouchState);
            return;
        }
    }
    public override void OnExit()
    {

    }
}
