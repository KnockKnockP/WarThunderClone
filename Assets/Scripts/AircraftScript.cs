using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal abstract class AircraftScript : MonoBehaviour, IHealth
    {
        [Header("Dependencies"), SerializeField] protected Rigidbody rigidbody;
        [SerializeField] private AircraftUI uiPrefab;

        [Header("Aerodynamics"), SerializeField] protected float minimumG = -3f;
        [SerializeField] protected float maximumG = 7.5f,
                                         maximumYawG = 1f,
                                         rollRate = 200f,
                                         maximumThrust = 238000f;

        [Header("Health"), Min(1f), SerializeField] private float maxHealth = 100f;

        [Header("Weapons"), SerializeField] private List<WeaponScript> weapons = new();
        [SerializeField] private List<WeaponType> weaponsTypes = new();
        [SerializeField] private List<int> ammos = new();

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

        private readonly Dictionary<WeaponType, int> _weapons = new();
        internal WeaponType SelectedWeapon;
        private WeaponScript SelectedWeaponScript => weapons.Find(weapon => weapon.Weapon == SelectedWeapon);

        internal int Ammo
        {
            get => _weapons.GetValueOrDefault(SelectedWeapon, 0);
            private set => _weapons[SelectedWeapon] = value;
        }

        protected virtual void Awake()
        {
            CurrentHealth = MaxHealth;

            for (int i = 0; i < weaponsTypes.Count; ++i)
                _weapons.Add(weaponsTypes[i], ammos[i]);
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

        internal bool TryConsumeAmmo(WeaponType weapon)
        {
            int ammo = _weapons[weapon];
            if (ammo <= 0)
                return false;

            _weapons[weapon] = ammo - 1;
            return true;
        }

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