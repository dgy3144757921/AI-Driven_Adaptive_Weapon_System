using UnityEngine;

public class RunState : PlayerStateBase
{
    public RunState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        Player.moveSpeed = Player.runSpeed;
        Player.SetPlayerFootSound(Player.runSound, true , 1.5f);//ÔÚ OnEnter Á¢¿ÌÆð²¥£¬±ÜÃâ×´Ì¬ÇÐ»»ÂýÒ»Ö¡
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
        Player.SetPlayerFootSound(Player.runSound, false , 1.5f);
    }
}
