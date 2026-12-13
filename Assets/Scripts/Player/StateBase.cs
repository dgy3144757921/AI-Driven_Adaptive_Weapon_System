using UnityEngine;

public abstract class StateBase
{
    protected PlayerController Player;

    public StateBase(PlayerController player)
    {
        Player = player;
    }
    public abstract void OnEnter();
    public abstract void OnUpdate();
    public abstract void OnExit();
}
