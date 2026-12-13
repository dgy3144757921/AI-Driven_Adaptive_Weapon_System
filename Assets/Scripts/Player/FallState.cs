using UnityEngine;

public class FallState : StateBase
{
    public FallState(PlayerController player) : base(player)
    {
    }

    public override void OnEnter()
    {
        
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

    }
}
