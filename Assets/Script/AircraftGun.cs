using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftGun : Gun
    {
        [Header("Dependencies"), SerializeField] private AircraftScript aircraft = null;

        [Header("Parameters"), Min(1f), SerializeField] private float roundsPerMinute = 600f;
        [Min(0f), SerializeField] private float damage = 10f;
        //m/s
        [Min(1f), SerializeField] private float muzzleSpeed = 1000f;
        protected override float RoundsPerMinute => roundsPerMinute;
        protected override float Damage => damage;
        internal override float MuzzleSpeed => muzzleSpeed;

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

        protected override void ConsumeAmmo() => --ammo;
    }
}