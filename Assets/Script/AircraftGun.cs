using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftGun : Gun
    {
        [Header("Dependencies"), SerializeField] private AircraftScript aircraft = null;
        protected override bool CanFire
        {
            get
            {
                bool aircraftReady = base.CanFire && !aircraft.IsReloading;
                if (!aircraftReady)
                    return false;

                bool selectedWithAmmo = aircraft.SelectedWeapon == Weapon && Ammo > 0;
                return selectedWithAmmo;
            }
        }
        [Header("Ammunition"), Min(0), SerializeField] private int ammo = 675;
        internal override int Ammo => ammo;
        internal int AmmoCapacity { get; private set; }

        private void Awake() => AmmoCapacity = ammo;

        internal void Reload() => ammo = AmmoCapacity;

        protected override bool TryConsumeAmmo()
        {
            if (!CanFire)
                return false;

            --ammo;
            return true;
        }
    }
}