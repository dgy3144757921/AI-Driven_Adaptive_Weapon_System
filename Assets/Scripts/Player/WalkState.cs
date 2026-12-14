using UnityEngine;
using UnityEngine.EventSystems;

public class WalkState : PlayerStateBase
{
    public WalkState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        Player.moveSpeed = Player.walkSpeed;
        Player.SetPlayerFootSound(Player.walkSound, true , 1f);//ÔÚ OnEnter Á¢¿ÌÆð²¥£¬±ÜÃâ×´Ì¬ÇÐ»»ÂýÒ»Ö¡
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
        Player.SetPlayerFootSound(Player.walkSound, false , 1f);
    }
}
