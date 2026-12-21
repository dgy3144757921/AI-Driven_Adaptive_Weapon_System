using UnityEngine;
using UnityEngine.EventSystems;
using static UnityEditor.Experimental.GraphView.GraphView;

public class WalkState : PlayerStateBase
{
    public WalkState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        Player.weapon.animator.SetBool(Player.weapon.walkBoolHash, true);//²¥·ÅÎäÆ÷¶¯»­
        Player.SetMovementSpread(Player.walkSpread);//ÉèÖÃ×¼ĞÇÀ©É¢

        Player.moveSpeed = Player.walkSpeed;
        Player.SetPlayerFootSound(Player.walkSound, true , 1f);//ÔÚ OnEnter Á¢¿ÌÆğ²¥£¬±ÜÃâ×´Ì¬ÇĞ»»ÂıÒ»Ö¡
    }
    public override void OnUpdate()
    {
        if (Player.vState == VerticalState.fall)//ÇĞ»»ÏÂÂä
        {
            Player.StateMachine.ChangeState(Player.FallState);
            return;
        }

        if (Player.hState == HorizontalState.idle)//ÇĞ»»´ı»ú
        {
            Player.StateMachine.ChangeState(Player.IdleState);
            return;
        }

        if (Player.hState == HorizontalState.run)//ÇĞ»»±¼ÅÜ 
        {
            Player.StateMachine.ChangeState(Player.RunState);
            return;
        }

        if (Player.hState == HorizontalState.crouch)//ÇĞ»»ÏÂ¶×
        {
            Player.StateMachine.ChangeState(Player.CrouchState);
            return;
        }
    }
    public override void OnExit()
    {
        Player.weapon.animator.SetBool(Player.weapon.walkBoolHash, false);//Í£Ö¹ÎäÆ÷¶¯»­
        Player.SetMovementSpread(0f);//½«Íæ¼ÒÒÆ¶¯Ôì³ÉµÄ×¼ĞÇÀ©É¢¹éÁã
        Player.SetPlayerFootSound(Player.walkSound, false , 1f);
    }
}
