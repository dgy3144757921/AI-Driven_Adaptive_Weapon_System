using UnityEngine;

public class RunState : PlayerStateBase
{
    public RunState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        Player.weapon.animator.SetBool(Player.weapon.runBoolHash, true);//播放武器动画
        Player.SetMovementSpread(Player.runSpread);//设置准星扩散

        Player.moveSpeed = Player.runSpeed;
        Player.SetPlayerFootSound(Player.runSound, true , 1.5f);//在 OnEnter 立刻起播，避免状态切换慢一帧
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

        if (Player.hState == HorizontalState.walk)//切换行走
        {
            Player.StateMachine.ChangeState(Player.WalkState);
            return;
        }

        if(Player.hState == HorizontalState.crouch)//切换下蹲
        {
            Player.StateMachine.ChangeState(Player.CrouchState);
            return;
        }
    }
    public override void OnExit()
    {
        Player.weapon.animator.SetBool(Player.weapon.runBoolHash, false);//停止武器动画 
        Player.SetMovementSpread(0f);//将玩家移动造成的准星扩散归零
        Player.SetPlayerFootSound(Player.runSound, false , 1.5f);
    }
}
