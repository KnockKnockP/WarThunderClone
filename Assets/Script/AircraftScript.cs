using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal abstract class AircraftScript : MonoBehaviour, IHealth
    {
        [Header("Dependencies"), SerializeField] protected Rigidbody rigidbody;
        [SerializeField] private AircraftUI uiPrefab;

        [Header("Health"), Min(1f), SerializeField] private float maxHealth = 100f;

        [Header("Weapons"), SerializeField] private List<WeaponScript> weapons = new();
        [SerializeField] private List<WeaponType> weaponsTypes = new();

        [Header("Pylons"), SerializeField] private Pylon[] pylons;

        private bool _hasPreviousVelocity;
        private Vector3 _previousVelocity;
        
        //m/s
        internal float Speed { get; private set; }
        //m
        internal float Altitude { get; private set; }
        internal float AoA { get; private set; }
        internal float GForce { get; private set; }

        private AircraftUI _ui;

        public float MaxHealth => maxHealth;

        private float _currentHealth;
        public float CurrentHealth
        {
            get => _currentHealth;
            set => _currentHealth = Mathf.Clamp(value,
                                                0f,
                                                MaxHealth);
        }

        internal WeaponType SelectedWeapon;
        private WeaponScript SelectedWeaponScript => weapons.Find(weapon => weapon.Weapon == SelectedWeapon);

        internal int Ammo => GetAmmo(SelectedWeapon);

        private int GetAmmo(WeaponType weaponType)
        {
            int ammo = 0;
            foreach (WeaponScript weapon in weapons)
                if (weapon != null && weapon.Weapon == weaponType)
                    ammo += weapon.Ammo;

            return Math.Min(ammo, int.MaxValue);
        }

        protected virtual void Awake()
        {
            CurrentHealth = MaxHealth;

            foreach (Pylon pylon in pylons)
                pylon.Initialize(rigidbody);
        }

        internal void CycleWeapon()
        {
            if (weaponsTypes.Count == 0)
                return;

            FireWeaponStop();
            SelectedWeapon = weaponsTypes[(weaponsTypes.IndexOf(SelectedWeapon) + 1) % weaponsTypes.Count];
        }

        internal virtual void FireWeaponStart()
        {
            if (Ammo <= 0)
                return;

            SelectedWeaponScript.FireWeaponStart();
        }

        internal virtual void FireWeaponStop() => SelectedWeaponScript.FireWeaponStop();

        internal void InstantiateUI()
        {
            if (uiPrefab != null)
            {
                _ui = Instantiate(uiPrefab);
                _ui.Initialize(this);
            }

            UpdateUI(0f);
        }

        protected void UpdateUI(float throttle)
        {
            if (_ui != null)
                _ui.SetData(this, throttle);
        }

        protected void ResetTelemetry()
        {
            _hasPreviousVelocity = false;
            UpdateTelemetry();
        }

        protected void UpdateTelemetry()
        {
            Quaternion worldToBody = Quaternion.Inverse(rigidbody.rotation);
            Vector3 velocity = rigidbody.linearVelocity;

            Speed = velocity.magnitude;
            Altitude = rigidbody.position.y;

            Vector3 localVelocity = worldToBody * velocity;
            AoA = Mathf.Atan2(-localVelocity.y, localVelocity.z) * Mathf.Rad2Deg;

            Vector3 acceleration = _hasPreviousVelocity ? (velocity - _previousVelocity) / Time.fixedDeltaTime : Vector3.zero;
            GForce = !_hasPreviousVelocity ? 0f : Vector3.ProjectOnPlane(acceleration - Physics.gravity, velocity.normalized).magnitude / 9.81f;

            _hasPreviousVelocity = true;
            _previousVelocity = velocity;
        }
    }
}