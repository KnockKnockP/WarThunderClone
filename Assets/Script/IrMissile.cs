using UnityEngine;

namespace WarThunderClone
{
    internal class IrMissile : Missile
    {
        [Header("Dependencies"), SerializeField] private IrSeeker seeker = null;
        internal IrSeeker Seeker => seeker;

        protected override void UpdateSensor() => seeker.Simulate();

        protected override void UpdateGuidance() => SetGuidanceAcceleration(Vector3.Cross(seeker.IrSourceAngularVelocity, aeroBody.Velocity) * pnValue);
    }
}