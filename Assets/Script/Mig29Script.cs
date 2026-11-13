using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Mig29Script : AircraftScript
    {
        [Header("Dependencies"), SerializeField]
        private AeroBody aeroBody;

        [Header("Visuals"), SerializeField] private Transform leftAileron;
        [SerializeField] private Transform rightAileron,
                                           leftElevator,
                                           rightElevator,
                                           leftRudder,
                                           rightRudder;
        private Transform[] _pivots;
        private Quaternion[] _neutralRotations;
        private readonly float[] _deflections;

        [Header("Infrared"), SerializeField] private IrSource[] engineSources;

        protected override void Awake()
        {
            base.Awake();

            InitializeControlSurfaces();
        }

        protected override void Start()
        {
            base.Start();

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
            AnimateControlSurfaces();
            UpdateEngineIrSources();
        }

        private void InitializeControlSurfaces()
        {
            _pivots = new[]
            {
                leftElevator,
                rightElevator,
                leftRudder,
                rightRudder,
                leftAileron,
                rightAileron
            };
            _neutralRotations = new Quaternion[_pivots.Length];
            for (int i = 0; i < _pivots.Length; i++)
                _neutralRotations[i] = _pivots[i].localRotation;
        }

        private void UpdateFlightControls()
        {
            float mach = aeroBody.Mach;
            float maximumG = Mathf.Min(aeroBody.MaximumG, mach > 0.85f ? 7f : 9f);
            float minimumG = Mathf.Max(aeroBody.MinimumG, mach > 0.85f ? -1.5f : -2.5f);
            float pull = -aircraftInput.Stick.x;
            aeroBody.PitchG = pull >= 0f
                ? pull * (maximumG - 1f) + 1f
                : pull * (1f - minimumG) + 1f;
            aeroBody.YawG = aircraftInput.Stick.y * aeroBody.MaximumYawG;
            aeroBody.RollRate = aircraftInput.Stick.z * aeroBody.MaximumRollRate;
            aeroBody.Throttle = aircraftInput.Throttle;
        }

        private void AnimateControlSurfaces()
        {
            Vector3 command = aircraftInput.Stick;
            Animate(0,
                    Mathf.Clamp(-command.x + command.z * 0.5f,
                                -1f,
                                1f) * 25f,
                    Vector3.right);
            Animate(1,
                    Mathf.Clamp(-command.x - command.z * 0.5f,
                                -1f,
                                1f) * 25f,
                    Vector3.right);
            Animate(2,
                    -command.y * 30f,
                    Vector3.up);
            Animate(3,
                    -command.y * 30f,
                    Vector3.up);
            Animate(4,
                    command.z * 20f,
                    Vector3.right);
            Animate(5,
                    -command.z * 20f,
                    Vector3.right);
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

        private void UpdateEngineIrSources()
        {
            foreach (IrSource source in engineSources)
                source.Level = aircraftInput.Throttle;
        }
    }
}