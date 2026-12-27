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
        Player.weapon.animator.SetBool(Player.weapon.walkBoolHash, true);//播放武器动画
        Player.SetMovementSpread(Player.walkSpread);//设置准星扩散

        Player.moveSpeed = Player.walkSpeed;
        Player.SetPlayerFootSound(Player.walkSound, true , 1f);//在 OnEnter 立刻起播，避免状态切换慢一帧
    }
    public override void OnUpdate()
    {
        if (Player.vState == VerticalState.fall)//切换下落
        {
            Player.StateMachine.ChangeState(Player.FallState);
            return;
        }

        if (Player.hState == HorizontalState.idle)//切换待机
        {
            Player.StateMachine.ChangeState(Player.IdleState);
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
        Player.weapon.animator.SetBool(Player.weapon.walkBoolHash, false);//停止武器动画 
        Player.SetMovementSpread(0f);//将玩家移动造成的准星扩散归零
        Player.SetPlayerFootSound(Player.walkSound, false , 1f);
    }
}
