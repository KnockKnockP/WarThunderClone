using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Mig29Script : AircraftScript
    {
        [Header("Dependencies"), SerializeField] private AeroBody aeroBody;

        [Header("Infrared"), SerializeField] private IrSource[] engineSources;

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
            UpdateEngineIrSources();
        }

        private void UpdateFlightControls()
        {
            float mach = aeroBody.Mach,
                  maximumG = Mathf.Min(aeroBody.MaximumG, mach > 0.85f ? 7f : 9f),
                  minimumG = Mathf.Max(aeroBody.MinimumG, mach > 0.85f ? -1.5f : -2.5f),
                  pull = -aircraftInput.Stick.x;
            
            aeroBody.PitchG = pull >= 0f ? pull * (maximumG - 1f) + 1f : pull * (1f - minimumG) + 1f;
            aeroBody.YawG = aircraftInput.Stick.y * aeroBody.MaximumYawG;
            aeroBody.RollRate = aircraftInput.Stick.z * aeroBody.MaximumRollRate;
            aeroBody.Throttle = aircraftInput.Throttle;
        }

        private void UpdateEngineIrSources()
        {
            foreach (IrSource source in engineSources)
                source.Level = aircraftInput.Throttle;
        }
    }
}