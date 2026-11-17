using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal abstract class AircraftScript : MonoBehaviour, IHealth
    {
        [Header("Dependencies"), SerializeField] protected Rigidbody rigidbody = null;
        [SerializeField] protected AircraftInput aircraftInput = null;
        [SerializeField] private AircraftRadar aircraftRadar = null;
        internal AircraftRadar Radar => aircraftRadar;
        [SerializeField] private RwrReceiver rwrReceiver = null;
        internal RwrReceiver Rwr => rwrReceiver;

        [SerializeField] private AircraftTelemetry telemetryPrefab = null;
        [SerializeField] private AircraftHUD hudPrefab = null;
        [SerializeField] private AircraftHmd hmdPrefab = null;
        [SerializeField] private RadarDisplay radarDisplayPrefab = null;
        private AircraftTelemetry _telemetry;
        private AircraftHUD _hud;
        private AircraftHmd _hmd;
        private RadarDisplay _radarDisplay;
        private WesternRwrDisplay _rwrDisplay;

        [Header("Units"), SerializeField] private PreferredUnit preferredUnit = PreferredUnit.Imperial;
        internal PreferredUnit PreferredUnit => preferredUnit;
        
        [Header("Control Surfaces"), SerializeField] private ControlSurface[] controlSurfaces = null;
        //degrees/s
        [Min(0f), SerializeField] private float controlSurfaceSpeed = 120f;
        private Quaternion[] _neutralRotations;
        private float[] _deflections;

        [Header("Health"), Min(1f), SerializeField] private float maxHealth = 100f;
        public float MaxHealth => maxHealth;
        private float _currentHealth;
        public float CurrentHealth
        {
            get => _currentHealth;
            set => _currentHealth = Mathf.Clamp(value,
                                                0f,
                                                MaxHealth);
        }

        [Header("Weapons"), SerializeField] private List<WeaponScript> weapons = new();
        private readonly List<WeaponType> _weaponTypes = new();
        private bool _loadoutInitialized;
        private WeaponScript _firingWeapon;
        
        [Header("Pylons"), SerializeField] protected Pylon[] pylons = null;
        internal WeaponType SelectedWeapon { get; private set; }
        internal int Ammo => SelectedWeapon != WeaponType.None ? GetAmmo(SelectedWeapon) : 0;

        [Header("Countermeasures"), SerializeField] private Transform dispenser = null;
        [SerializeField] private Transform alternateDispenser = null;
        private bool _useAlternateDispenser;
        
        [Header("Flares"), SerializeField] private Flare flarePrefab = null;
        //m/s
        [Min(0f), SerializeField] private float flareEjectionSpeed = 10f;
        [Min(0), SerializeField] private int flareCount;

        private bool _hasPreviousVelocity;
        private Vector3 _previousVelocity;
        //m/s
        internal float Speed { get; private set; }
        internal float Mach => Atmosphere.GetMachNumber(Speed, Altitude);
        //m
        internal float Altitude { get; private set; }
        internal float GForce { get; private set; }
        //degrees
        internal float AoA { get; private set; }
        //m/s^2
        internal float SpeedChangeRate { get; private set; }

        private void Awake()
        {
            CurrentHealth = MaxHealth;
            InitializeControlSurfaces();
        }

        protected virtual void Start() => InitializeLoadout();

        protected virtual void LateUpdate()
        {
            UpdateTelemetryUI(aircraftInput.Throttle);
            AnimateControlSurfaces();
        }

        private void OnDestroy()
        {
            if (_telemetry != null)
                Destroy(_telemetry.gameObject);
            
            if (_hud != null)
                Destroy(_hud.gameObject);
            
            if (_hmd != null)
                Destroy(_hmd.gameObject);

            if (_radarDisplay != null)
                Destroy(_radarDisplay.gameObject);

            if (_rwrDisplay != null)
                Destroy(_rwrDisplay.gameObject);
        }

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
                ConfigureLoadout(loadout);

            Transform weaponOwner = owner != null ? owner : transform;
            foreach (WeaponScript weapon in weapons)
                weapon.Owner = weaponOwner;

            foreach (Pylon pylon in pylons)
                pylon.Initialize(rigidbody, weaponOwner);

            UpdateWeaponTypes();
            SelectedWeapon = _weaponTypes.Count > 0 ? _weaponTypes[0] : WeaponType.None;

            _loadoutInitialized = true;
        }

        protected virtual void ConfigureLoadout(AircraftLoadoutDefinition loadout) {}

        private void UpdateWeaponTypes()
        {
            _weaponTypes.Clear();

            foreach (WeaponScript weapon in weapons)
                if (weapon != null &&
                    weapon.Ammo > 0 &&
                    weapon.Weapon != WeaponType.None &&
                    !_weaponTypes.Contains(weapon.Weapon))
                    _weaponTypes.Add(weapon.Weapon);

            foreach (Pylon pylon in pylons)
                pylon.GetWeaponTypes(_weaponTypes);
        }

        private void UpdateTelemetryUI(float throttle) => _telemetry.SetData(this, throttle);

        private void AnimateControlSurfaces()
        {
            Vector3 command = aircraftInput.Stick;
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
            SpeedChangeRate = _hasPreviousVelocity ? (Speed - _previousVelocity.magnitude) / Time.fixedDeltaTime : 0f;
            Altitude = rigidbody.position.y;

            Vector3 localVelocity = worldToBody * velocity;
            AoA = Mathf.Atan2(-localVelocity.y, localVelocity.z) * Mathf.Rad2Deg;

            Vector3 acceleration = _hasPreviousVelocity ? (velocity - _previousVelocity) / Time.fixedDeltaTime : Vector3.zero;
            GForce = !_hasPreviousVelocity ? 0f : Vector3.ProjectOnPlane(acceleration - Physics.gravity, velocity.normalized).magnitude / 9.81f;

            _hasPreviousVelocity = true;
            _previousVelocity = velocity;
        }

        internal FlightState CaptureFlightState() => new()
        {
            Position = rigidbody.position,
            Rotation = rigidbody.rotation,
            Velocity = rigidbody.linearVelocity,
            AngularVelocity = rigidbody.angularVelocity,
            Throttle = aircraftInput.Throttle
        };

        internal void ApplyFlightState(FlightState state)
        {
            rigidbody.position = state.Position;
            rigidbody.rotation = state.Rotation;
            rigidbody.linearVelocity = state.Velocity;
            rigidbody.angularVelocity = state.AngularVelocity;
            rigidbody.PublishTransform();

            foreach (Pylon pylon in pylons)
                pylon.SynchronizeAttachedBodies();

            aircraftInput.SetThrottle(state.Throttle);

            ResetTelemetry();
        }

        internal void RefreshWeaponCollisions()
        {
            foreach (Pylon pylon in pylons)
                pylon.RefreshOwnerCollisions();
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

        internal WeaponScript GetNextWeapon() => GetNextWeapon(out _);

        private WeaponScript GetNextWeapon(out Pylon sourcePylon)
        {
            sourcePylon = null;
            if (SelectedWeapon == WeaponType.None)
                return null;

            foreach (WeaponScript weapon in weapons)
                if (weapon != null &&
                    weapon.Weapon == SelectedWeapon &&
                    weapon.Ammo > 0)
                    return weapon;

            foreach (Pylon pylon in pylons)
            {
                WeaponScript weapon = pylon.GetNextWeapon(SelectedWeapon);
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
            if (flareCount <= 0 ||
                flarePrefab == null ||
                dispenser == null)
                return;

            Transform flareDispenser = _useAlternateDispenser && alternateDispenser != null ? alternateDispenser : dispenser;
            Flare flare = Instantiate(flarePrefab,
                                      flareDispenser.position,
                                      flareDispenser.rotation);
            flare.Initialize(GetPointVelocity(flareDispenser.position) + flareDispenser.forward * flareEjectionSpeed);
            ProjectileCollisions.IgnoreOwner(flare.transform, transform);

            _useAlternateDispenser = !_useAlternateDispenser;
            --flareCount;
        }

        internal void FireWeaponStart()
        {
            WeaponScript weapon = GetNextWeapon(out Pylon sourcePylon);
            if (weapon == null)
            {
                FireWeaponStop();
                return;
            }

            if (sourcePylon != null)
            {
                FireWeaponStop();
                if (weapon is RadarMissile radarMissile && !radarMissile.TryPrepareLaunch(aircraftRadar))
                    return;

                sourcePylon.TryRelease(weapon);
                return;
            }

            if (_firingWeapon != weapon)
                FireWeaponStop();

            _firingWeapon = weapon;
            weapon.FireWeaponStart();
        }

        internal void InstantiateUI()
        {
            if (_telemetry == null)
                _telemetry = Instantiate(telemetryPrefab);

            if (_hud == null)
            {
                _hud = Instantiate(hudPrefab);
                _hud.Initialize(this);
            }

            if (hmdPrefab != null && _hmd == null)
            {
                _hmd = Instantiate(hmdPrefab);
                _hmd.Initialize(this);
            }

            if (_radarDisplay == null)
            {
                _radarDisplay = Instantiate(radarDisplayPrefab);
                _radarDisplay.Initialize(this);
            }

            if (_rwrDisplay == null && rwrReceiver is WesternRwr westernRwr)
                _rwrDisplay = westernRwr.CreateDisplay();

            _telemetry.gameObject.SetActive(true);
            _hud.gameObject.SetActive(true);
            
            if (_hmd != null)
                _hmd.gameObject.SetActive(true);
            
            _radarDisplay.gameObject.SetActive(true);
            
            if (_rwrDisplay != null)
                _rwrDisplay.gameObject.SetActive(true);

            UpdateTelemetryUI(aircraftInput.Throttle);
        }

        internal void SetUIVisible(bool visible)
        {
            if (visible)
                InstantiateUI();
            else
            {
                _telemetry.gameObject.SetActive(false);
                _hud.gameObject.SetActive(false);
                
                if (_hmd != null)
                    _hmd.gameObject.SetActive(false);
                
                _radarDisplay.gameObject.SetActive(false);
                
                if (_rwrDisplay != null)
                    _rwrDisplay.gameObject.SetActive(false);
            }
        }

        private int GetAmmo(WeaponType weaponType)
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