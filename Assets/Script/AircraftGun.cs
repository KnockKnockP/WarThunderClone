using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftGun : Gun
    {
        [Header("Dependencies"), SerializeField] private AircraftScript aircraft;

        protected override bool CanFire => base.CanFire &&
                                           aircraft.SelectedWeapon == Weapon &&
                                           aircraft.Ammo > 0;
        protected override bool TryConsumeAmmo() => aircraft.SelectedWeapon == Weapon && aircraft.TryConsumeAmmo(Weapon);
    }
}