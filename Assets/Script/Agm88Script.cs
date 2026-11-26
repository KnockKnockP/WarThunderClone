using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Agm88Script : Missile
    {
        [Header("Dependencies"), SerializeField] private Agm88Seeker seeker = null;
        internal Agm88Seeker Seeker => seeker;
        protected override bool IsImpactFuzeArmed => IsProximityFuzeArmed;

        internal override bool TryPrepareRelease()
        {
            if (Launched ||
                !isActiveAndEnabled ||
                seeker == null ||
                !seeker.isActiveAndEnabled)
                return false;

            seeker.Simulate();
            return seeker.HasSelectedSignal;
        }

        protected override void UpdateSensor() => seeker.Simulate();

        protected override void UpdateGuidance()
        {
            if (seeker.HasSelectedSignal)
                SetGuidanceAcceleration(Vector3.Cross(seeker.SelectedSignalAngularVelocity, aeroBody.Velocity) * pnValue);
        }

        protected override void OnLaunched() => seeker.CommitLaunch();
    }
}