public abstract class PlayerStateBase : StateBase<PlayerController>
{
    protected PlayerController Player => Owner;

    protected PlayerStateBase(PlayerController player) : base(player)
    {
    }
}
