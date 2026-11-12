using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Mig29Script : AircraftScript
    {
        [Header("Dependencies"), SerializeField]
        private AeroBody aeroBody;


        [Header("Visuals"), SerializeField] private Transform leftStabilator, rightStabilator;
        [SerializeField] private IrSource[] engineSources;

        private Quaternion _leftNeutralRotation, _rightNeutralRotation;
        private float _leftDeflection, _rightDeflection;

        protected override void Awake()
        {
            base.Awake();

            _leftNeutralRotation = leftStabilator.localRotation;
            _rightNeutralRotation = rightStabilator.localRotation;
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

        protected override void LateUpdate()
        {
            base.LateUpdate();
            AnimateControlSurfaces();
            UpdateEngineIrSources();
        }

        private void AnimateControlSurfaces()
        {
            Vector3 command = aircraftInput.Stick;
            _leftDeflection = Mathf.MoveTowards(_leftDeflection,
                Mathf.Clamp(-command.x + command.z * 0.5f, -1f, 1f) * 25f,
                120f * Time.deltaTime);
            _rightDeflection = Mathf.MoveTowards(_rightDeflection,
                Mathf.Clamp(-command.x - command.z * 0.5f, -1f, 1f) * 25f,
                120f * Time.deltaTime);
            leftStabilator.localRotation = _leftNeutralRotation * Quaternion.AngleAxis(_leftDeflection, Vector3.right);
            rightStabilator.localRotation =
                _rightNeutralRotation * Quaternion.AngleAxis(_rightDeflection, Vector3.right);
        }

        private void UpdateEngineIrSources()
        {
            foreach (IrSource source in engineSources)
                source.Level = aircraftInput.Throttle;
        }
    }
}
