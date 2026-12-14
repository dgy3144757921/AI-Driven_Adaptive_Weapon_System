public class StateMachine<TOwner>
{
    public TOwner Owner { get; private set; }
    public StateBase<TOwner> CurrentState { get; private set; }

    public StateMachine(TOwner owner)
    {
        Owner = owner;
    }

    public void ChangeState(StateBase<TOwner> newState)
    {
        if (newState == CurrentState) return;

        CurrentState?.OnExit();
        CurrentState = newState;
        CurrentState?.OnEnter();
    }

    public void Update()
    {
        CurrentState?.OnUpdate();
    }
}
