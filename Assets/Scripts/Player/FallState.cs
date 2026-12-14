using UnityEngine;

public class FallState : PlayerStateBase
{
    private float fallStartTime;//本次开始下落的时间

    public FallState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        fallStartTime = Time.time;
    }
    public override void OnUpdate()
    {
        if (Player.vState == VerticalState.grounded)//落地，按当前水平输入进入对应地面状态
        {
            Player.StateMachine.ChangeState(Player.GroundedState);
            return;
        }

        Player.verticalVelocity += Player.gravity * Time.deltaTime;
        if(Player.moveDirection.sqrMagnitude > Player.eps) 
        { 
            if(Player.moveSpeed <  Player.eps) Player.moveSpeed = Player.walkSpeed;
        }
        else
        {
            Player.moveSpeed = 0f;
        }
    }
    public override void OnExit()
    {
        //当滞空时间大于最短滞空时间，播放落地音效
        if (Time.time - fallStartTime >= Player.landSoundMinAirTime)
        {
            Player.PlayPlayersfxSound(Player.landSound);
        }
    }
}
