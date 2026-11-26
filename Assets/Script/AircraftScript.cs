using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal abstract class AircraftScript : MonoBehaviour, IHealth
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;
        [SerializeField] protected AeroBody aeroBody = null;
        protected virtual float MinimumG => aeroBody.MinimumG;
        protected virtual float MaximumG => aeroBody.MaximumG;
        [SerializeField] private AircraftControls controls = null;
        internal AircraftControls Controls => controls;
        [SerializeField] private AircraftRadar aircraftRadar = null;
        internal AircraftRadar Radar => aircraftRadar;
        [SerializeField] private RwrReceiver rwrReceiver = null;
        internal RwrReceiver Rwr => rwrReceiver;

        [Header("Units"), SerializeField] private PreferredUnit preferredUnit = PreferredUnit.Imperial;
        internal PreferredUnit PreferredUnit => preferredUnit;
        
        [Header("Control Surfaces"), SerializeField] private ControlSurface[] controlSurfaces = null;
        //degrees/s
        [Min(0f), SerializeField] private float controlSurfaceSpeed = 120f;
        private Quaternion[] _neutralRotations;
        private float[] _deflections;

        [Header("Infrared"), SerializeField] private IrSource[] engineSources = Array.Empty<IrSource>();
        internal IrSource[] EngineSources => engineSources;

        [Header("Health"), Min(1f), SerializeField] private float maxHealth = 100f;
        private float _currentHealth;
        internal bool IsDestroyed { get; private set; }

        [Header("Weapons"), SerializeField] private List<WeaponScript> weapons = new();
        private readonly List<WeaponType> _weaponTypes = new();
        private bool _loadoutInitialized;
        private bool _hasPylonLoadout;
        private WeaponScript _firingWeapon;
        
        [Header("Pylons"), SerializeField] protected Pylon[] pylons = null;
        internal WeaponType SelectedWeapon { get; private set; }
        internal int Ammo => SelectedWeapon != WeaponType.None ? GetAmmo(SelectedWeapon) : 0;

        private float _reloadEndTime;
        internal bool IsReloading => _reloadEndTime > 0f;
        internal int ReloadSecondsRemaining => Mathf.CeilToInt(Mathf.Max(0f, _reloadEndTime - Time.time));

        [Header("Countermeasures"), SerializeField] private Transform dispenser = null;
        [SerializeField] private Transform alternateDispenser = null;
        private bool _useAlternateDispenser;
        
        [Header("Flares"), SerializeField] private Flare flarePrefab = null;
        //m/s
        [Min(0f), SerializeField] private float flareEjectionSpeed = 10f;
        [Min(0), SerializeField] private int flareCount;
        private int _flareCapacity;
        internal int FlareCount => flareCount;

        [Header("Chaff"), SerializeField] private Chaff chaffPrefab = null;
        [Min(0), SerializeField] private int chaffCount = 30;
        private int _chaffCapacity;
        internal int ChaffCount => chaffCount;

        private FlightState? _pendingFlightState;
        private bool _hasPreviousVelocity;
        private Vector3 _previousVelocity;
        //m/s
        internal float Speed { get; private set; }
        internal float Mach => Atmosphere.GetMachNumber(Speed, Altitude);
        //m
        internal float Altitude { get; private set; }
        internal float GForce { get; private set; }
        internal float MaximumNormalGForce { get; private set; }
        //degrees
        internal float AoA { get; private set; }
        //m/s^2
        internal float SpeedChangeRate { get; private set; }

        public float MaxHealth => maxHealth;
        public float CurrentHealth
        {
            get => _currentHealth;
            set
            {
                if (IsDestroyed)
                    return;

                _currentHealth = Mathf.Clamp(value,
                                             0f,
                                             MaxHealth);
                if (_currentHealth > 0f)
                    return;

                IsDestroyed = true;
                FireWeaponStop();
            }
        }

        private void Awake()
        {
            CurrentHealth = MaxHealth;
            _flareCapacity = flareCount;
            _chaffCapacity = chaffCount;
            InitializeControlSurfaces();
        }

        private void OnEnable()
        {
            if (_pendingFlightState.HasValue)
                ApplyFlightState(_pendingFlightState.Value);

            UpdateReload();
        }

        protected virtual void Start()
        {
            InitializeLoadout();
            RefreshWeaponCollisions();
            ResetTelemetry();
        }

        private void OnCollisionEnter(Collision collision)
        {
            GameManager manager = GameManager.Instance;
            if (manager != null && collision.gameObject.layer == LayerMask.NameToLayer("World"))
                manager.OnGroundCollision(this);
        }

        private void Update() => UpdateReload();

        protected virtual void LateUpdate()
        {
            AnimateControlSurfaces();
            foreach (IrSource source in engineSources)
                source.Level = controls.Throttle;
        }

        protected void UpdateFlightControls()
        {
            float pull = -controls.Stick.x;
            aeroBody.PitchG = pull >= 0f ? pull * (MaximumG - 1f) + 1f : pull * (1f - MinimumG) + 1f;
            aeroBody.YawG = controls.Stick.y * aeroBody.MaximumYawG;
            aeroBody.RollRate = controls.Stick.z * aeroBody.MaximumRollRate;
            aeroBody.Throttle = controls.Throttle;
        }

        internal float GetPitchInput(float load) => load >= 1f ? -(load - 1f) / (MaximumG - 1f) : (1f - load) / (1f - MinimumG);

        private void InitializeControlSurfaces()
        {
            _neutralRotations = new Quaternion[controlSurfaces.Length];
            _deflections = new float[controlSurfaces.Length];
            
            for (int i = 0; i < controlSurfaces.Length; i++)
                _neutralRotations[i] = controlSurfaces[i].Pivot.localRotation;
        }

        internal void InitializeLoadout(AircraftLoadoutDefinition loadout = null, Transform owner = null)
        {
            if (_loadoutInitialized)
                return;

            if (loadout != null)
            {
                AircraftLoadoutDefinition aircraftLoadout = Instantiate(loadout);
                ConfigureLoadout(aircraftLoadout);
                Destroy(aircraftLoadout);
            }

            Transform weaponOwner = owner != null ? owner : transform;
            foreach (WeaponScript weapon in weapons)
                weapon.Owner = weaponOwner;

            foreach (Pylon pylon in pylons)
            {
                pylon.Initialize(rigidbody, weaponOwner);
                _hasPylonLoadout |= pylon.HasAmmo();
            }

            UpdateWeaponTypes();
            SelectedWeapon = _weaponTypes.Count > 0 ? _weaponTypes[0] : WeaponType.None;

            _loadoutInitialized = true;
        }

        protected virtual void ConfigureLoadout(AircraftLoadoutDefinition loadout) {}

        private void UpdateWeaponTypes()
        {
            _weaponTypes.Clear();

            foreach (WeaponScript weapon in weapons)
            {
                bool hasAmmo = weapon != null && weapon.Ammo > 0;
                bool isSelectable = hasAmmo && weapon.Weapon != WeaponType.None;
                if (isSelectable && !_weaponTypes.Contains(weapon.Weapon))
                    _weaponTypes.Add(weapon.Weapon);
            }

            foreach (Pylon pylon in pylons)
                pylon.GetWeaponTypes(_weaponTypes);
        }

        private void AnimateControlSurfaces()
        {
            Vector3 command = controls.Stick;
            for (int i = 0; i < controlSurfaces.Length; i++)
            {
                ControlSurface surface = controlSurfaces[i];
                float target = Mathf.Clamp(Vector3.Dot(command, surface.InputWeights),
                                           surface.MinimumAngle,
                                           surface.MaximumAngle);
                
                _deflections[i] = Mathf.MoveTowards(_deflections[i],
                                                    target,
                                                    controlSurfaceSpeed * Time.deltaTime);
                surface.Pivot.localRotation = _neutralRotations[i] * Quaternion.AngleAxis(_deflections[i], Vector3.right);
            }
        }

        private void ResetTelemetry()
        {
            _hasPreviousVelocity = false;
            UpdateTelemetry();
        }

        protected void UpdateTelemetry()
        {
            Quaternion worldToBody = Quaternion.Inverse(rigidbody.rotation);
            Vector3 velocity = rigidbody.linearVelocity;

            Speed = velocity.magnitude;
            SpeedChangeRate = _hasPreviousVelocity ? (Speed - _previousVelocity.magnitude) / Time.fixedDeltaTime : 0f;
            Altitude = rigidbody.position.y;

            Vector3 localVelocity = worldToBody * velocity;
            AoA = Mathf.Atan2(-localVelocity.y, localVelocity.z) * Mathf.Rad2Deg;

            Vector3 acceleration = _hasPreviousVelocity ? (velocity - _previousVelocity) / Time.fixedDeltaTime : Vector3.zero, specificForce = acceleration - Physics.gravity;

            const float standardGravity = 9.81f;
            GForce = !_hasPreviousVelocity ? 0f : Vector3.Dot(specificForce, rigidbody.rotation * Vector3.up) / standardGravity;
            MaximumNormalGForce = Mathf.Max(MaximumNormalGForce, GForce);

            _hasPreviousVelocity = true;
            _previousVelocity = velocity;
        }

        internal FlightState CaptureFlightState() => _pendingFlightState ?? new()
        {
            Position = rigidbody.position,
            Rotation = rigidbody.rotation,
            Velocity = rigidbody.linearVelocity,
            AngularVelocity = rigidbody.angularVelocity,
            Throttle = controls.Throttle,
            Stick = controls.Stick
        };

        internal void ApplyFlightState(FlightState state)
        {
            transform.SetPositionAndRotation(state.Position, state.Rotation);
            controls.SetThrottle(state.Throttle);
            controls.Stick = state.Stick;
            if (!gameObject.activeInHierarchy)
            {
                _pendingFlightState = state;
                return;
            }

            _pendingFlightState = null;
            rigidbody.position = state.Position;
            rigidbody.rotation = state.Rotation;
            rigidbody.linearVelocity = state.Velocity;
            rigidbody.angularVelocity = state.AngularVelocity;
            rigidbody.PublishTransform();

            foreach (Pylon pylon in pylons)
                pylon.SynchronizeAttachedBodies();

            ResetTelemetry();
        }

        internal void RefreshWeaponCollisions()
        {
            foreach (Pylon pylon in pylons)
                pylon.RefreshOwnerCollisions();
        }

        internal void DisableFlight()
        {
            controls.Stick = Vector3.zero;
            controls.SetThrottle(0f);
            aeroBody.Throttle = 0f;
            enabled = false;
        }

        internal void Reload(bool checkAmmo = false)
        {
            if (IsDestroyed || IsReloading)
                return;

            bool ammoCheckPreventsReload = checkAmmo && !IsOutOfAmmo();
            if (ammoCheckPreventsReload)
                return;

            const float reloadDurationSeconds = 60f;
            _reloadEndTime = Time.time + reloadDurationSeconds;
            FireWeaponStop();
        }

        private bool IsOutOfAmmo()
        {
            if (!_hasPylonLoadout)
                return false;

            foreach (Pylon pylon in pylons)
                if (pylon.HasAmmo())
                    return false;

            return true;
        }

        private void UpdateReload()
        {
            if (!IsReloading || Time.time < _reloadEndTime)
                return;

            foreach (WeaponScript weapon in weapons)
                if (weapon is AircraftGun gun)
                    gun.Reload();

            foreach (Pylon pylon in pylons)
                pylon.Reload();

            flareCount = _flareCapacity;
            chaffCount = _chaffCapacity;
            
            UpdateWeaponTypes();
            if (SelectedWeapon == WeaponType.None && _weaponTypes.Count > 0)
                SelectedWeapon = _weaponTypes[0];

            _reloadEndTime = 0f;
        }

        internal void CycleWeapon()
        {
            FireWeaponStop();
            UpdateWeaponTypes();

            SelectedWeapon = _weaponTypes.Count > 0 ? _weaponTypes[(_weaponTypes.IndexOf(SelectedWeapon) + 1) % _weaponTypes.Count] : WeaponType.None;
        }

        internal void FireWeaponStop()
        {
            WeaponScript weapon = _firingWeapon;
            _firingWeapon = null;

            if (weapon != null)
                weapon.FireWeaponStop();
        }

        internal WeaponScript GetNextWeapon() => GetNextWeapon(SelectedWeapon);

        internal WeaponScript GetNextWeapon(WeaponType weaponType) => GetNextWeapon(weaponType, out _);

        private WeaponScript GetNextWeapon(WeaponType weaponType, out Pylon sourcePylon)
        {
            sourcePylon = null;
            if (weaponType == WeaponType.None)
                return null;

            foreach (WeaponScript weapon in weapons)
            {
                bool matchesWeaponType = weapon != null && weapon.Weapon == weaponType;
                if (matchesWeaponType && weapon.Ammo > 0)
                    return weapon;
            }

            foreach (Pylon pylon in pylons)
            {
                WeaponScript weapon = pylon.GetNextWeapon(weaponType);
                if (weapon == null)
                    continue;

                sourcePylon = pylon;
                return weapon;
            }

            return null;
        }

        internal Vector3 GetPointVelocity(Vector3 position) => rigidbody.GetPointVelocity(position);

        internal void DispenseFlare()
        {
            if (IsReloading || flareCount <= 0)
                return;

            Transform flareDispenser = GetCountermeasureDispenser();
            Flare flare = Instantiate(flarePrefab,
                                      flareDispenser.position,
                                      flareDispenser.rotation);
            flare.Initialize(GetPointVelocity(flareDispenser.position) + flareDispenser.forward * flareEjectionSpeed);
            ProjectileCollisions.IgnoreOwner(flare.transform, transform);

            --flareCount;
        }

        internal void DispenseChaff()
        {
            if (IsReloading || chaffCount <= 0)
                return;

            Transform chaffDispenser = GetCountermeasureDispenser();
            Chaff chaff = Instantiate(chaffPrefab,
                                      chaffDispenser.position,
                                      chaffDispenser.rotation);
            chaff.Initialize(GetPointVelocity(chaffDispenser.position));
            --chaffCount;
        }

        private Transform GetCountermeasureDispenser()
        {
            Transform next = _useAlternateDispenser && alternateDispenser != null ? alternateDispenser : dispenser;
            _useAlternateDispenser = !_useAlternateDispenser;
            return next;
        }

        internal void FireWeaponStart() => TryFireWeapon(SelectedWeapon);

        internal bool TryFireWeapon(WeaponType weaponType)
        {
            if (IsDestroyed || IsReloading)
                return false;

            WeaponScript weapon = GetNextWeapon(weaponType, out Pylon sourcePylon);
            if (weapon == null)
            {
                FireWeaponStop();
                return false;
            }

            if (sourcePylon != null)
            {
                FireWeaponStop();
                if (weapon is RadarMissile radarMissile && !radarMissile.TryPrepareLaunch(aircraftRadar))
                    return false;

                if (!sourcePylon.TryRelease(weapon))
                    return false;

                SelectedWeapon = weaponType;
                return true;
            }

            if (!weapon.TryPrepareRelease())
                return false;

            if (_firingWeapon != weapon)
                FireWeaponStop();

            SelectedWeapon = weaponType;
            _firingWeapon = weapon;
            weapon.FireWeaponStart();
            return true;
        }

        internal int GetAmmo(WeaponType weaponType)
        {
            int ammo = 0;
            foreach (WeaponScript weapon in weapons)
                if (weapon != null && weapon.Weapon == weaponType)
                    ammo += weapon.Ammo;

            foreach (Pylon pylon in pylons)
                ammo += pylon.GetAmmo(weaponType);

            return ammo;
        }
    }
}