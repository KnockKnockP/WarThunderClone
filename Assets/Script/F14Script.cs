using UnityEngine;

namespace WarThunderClone
{
    internal sealed class F14Script : AircraftScript
    {
        [Header("Dependencies"), SerializeField] private AeroBody aeroBody;

        [Header("Visuals"), SerializeField] private Transform leftElevator, rightElevator;
        [SerializeField] private Transform leftSpoiler, rightSpoiler;
        [SerializeField] private Transform[] rudders;

        [Header("Infrared"), SerializeField] private IrSource[] engineSources;

        //m/s
        [Header("Initial State"), Min(0f), SerializeField] private float initialSpeed = 200f;

        private Transform[] _pivots;
        private Quaternion[] _neutralRotations;
        private readonly float[] _deflections = new float[6];

        protected override void Awake()
        {
            base.Awake();
            InitializeControlSurfaces();
        }

        protected override void Start()
        {
            base.Start();

            rigidbody.linearVelocity = rigidbody.rotation * Vector3.forward * initialSpeed;
            rigidbody.angularVelocity = Vector3.zero;

            ResetTelemetry();
        }

        private void FixedUpdate()
        {
            UpdateTelemetry();
            UpdateFlightControls();
            aeroBody.Simulate();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            UpdateEngineIrSources();
            AnimateControlSurfaces();
        }
        
        private void InitializeControlSurfaces()
        {
            _pivots = new[]
            {
                leftSpoiler,
                rightSpoiler,
                leftElevator,
                rightElevator,
                rudders[0],
                rudders[1]
            };
            _neutralRotations = new Quaternion[_pivots.Length];
            for (int i = 0; i < _pivots.Length; ++i)
                _neutralRotations[i] = _pivots[i].localRotation;
        }

        protected override void ConfigureLoadout(AircraftLoadoutDefinition loadout)
        {
            if (loadout is not F14AircraftLoadoutDefinition f14Loadout)
                return;

            LoadoutManager manager = LoadoutManager.Instance;
            pylons[0].SetLoadout(manager.GetWeaponPrefab(f14Loadout.leftOuterPylonSide), 0);
            pylons[1].SetLoadout(manager.GetWeaponPrefab(f14Loadout.rightOuterPylonSide), 0);

            WeaponScript mk82 = manager.GetWeaponPrefab(WeaponType.Mk_82);
            if (f14Loadout.leftOuterPylonBottom == WeaponType.Mk_82)
            {
                pylons[0].SetLoadout(mk82, 1);
                pylons[0].SetLoadout(mk82, 2);
            } else
                pylons[0].SetLoadout(manager.GetWeaponPrefab(f14Loadout.leftOuterPylonBottom), 1);
            if (f14Loadout.rightOuterPylonBottom == WeaponType.Mk_82)
            {
                pylons[1].SetLoadout(mk82, 1);
                pylons[1].SetLoadout(mk82, 2);
            } else
                pylons[1].SetLoadout(manager.GetWeaponPrefab(f14Loadout.rightOuterPylonBottom), 1);
        }
        
        private void UpdateFlightControls()
        {
            float pull = -aircraftInput.Stick.x;
            aeroBody.PitchG = pull >= 0f ? pull * (aeroBody.MaximumG - 1f) + 1f : pull * (1f - aeroBody.MinimumG) + 1f;
            aeroBody.YawG = aircraftInput.Stick.y * aeroBody.MaximumYawG;
            aeroBody.RollRate = aircraftInput.Stick.z * aeroBody.MaximumRollRate;
            aeroBody.Throttle = aircraftInput.Throttle;
        }

        private void UpdateEngineIrSources()
        {
            foreach (IrSource source in engineSources)
                source.Level = aircraftInput.Throttle;
        }

        private void AnimateControlSurfaces()
        {
            Vector3 command = aircraftInput.Stick;
            Animate(0,
                    Mathf.Max(0f, command.z) * 45f,
                    new Vector3(1f,
                                0f,
                                0.2f).normalized);
            Animate(1,
                    Mathf.Max(0f, -command.z) * 45f,
                    new Vector3(1f,
                                0f,
                                -0.2f).normalized);

            Animate(2,
                    Mathf.Clamp(-command.x + command.z * 0.5f,
                                -1f,
                                1f) * 25f,
                    Vector3.right);
            Animate(3,
                    Mathf.Clamp(-command.x - command.z * 0.5f,
                                -1f,
                                1f) * 25f,
                    Vector3.right);

            Animate(4,
                    -command.y * 30f,
                    Vector3.up);
            Animate(5,
                    -command.y * 30f,
                    Vector3.up);
        }

        private void Animate(int index,
                             float target,
                             Vector3 axis)
        {
            _deflections[index] = Mathf.MoveTowards(_deflections[index],
                                                    target,
                                                    120f * Time.deltaTime);
            _pivots[index].localRotation = _neutralRotations[index] * Quaternion.AngleAxis(_deflections[index], axis);
        }
    }
}