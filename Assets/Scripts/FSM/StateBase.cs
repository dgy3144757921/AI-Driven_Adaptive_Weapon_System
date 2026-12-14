public abstract class StateBase<TOwner>
{
    protected TOwner Owner;

    protected StateBase(TOwner owner)
    {
        Owner = owner;
    }

    public abstract void OnEnter();
    public abstract void OnUpdate();
    public abstract void OnExit();
}
