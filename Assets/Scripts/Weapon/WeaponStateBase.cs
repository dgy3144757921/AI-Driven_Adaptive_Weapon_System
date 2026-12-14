public abstract class WeaponStateBase : StateBase<Weapon_AutomaticGun>
{
    protected Weapon_AutomaticGun Weapon => Owner;

    protected WeaponStateBase(Weapon_AutomaticGun weapon) : base(weapon)
    {
    }
}
