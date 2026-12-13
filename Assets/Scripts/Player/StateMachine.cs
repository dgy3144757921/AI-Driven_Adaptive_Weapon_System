using UnityEngine;

public class StateMachine
{
    public PlayerController Player { get; private set; }
    public StateBase CurrentState { get; private set; }
    public StateMachine(PlayerController player)
    {
        Player = player;
    }

    public void ChangeState(StateBase newstate)
    {
        if (newstate == CurrentState) return;

        CurrentState?.OnExit();
        CurrentState = newstate;
        CurrentState?.OnEnter();
    }

    public void Update()
    {
        CurrentState?.OnUpdate();
    }
}
