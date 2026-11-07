using UnityEngine;

namespace WarThunderClone
{
    internal class IrMissile : Missile
    {
        //TODO: More research on this
        private const float NavigationConstant = 3f;

        [Header("Dependencies"), SerializeField] private IrSeeker seeker;
        
        private Vector3 _losRate;

        //protected IrSeeker Seeker => seeker;

        protected override void UpdateSensor()
        {
            Vector3 previousIrSourceDirection = seeker.IrSourceDirection;
            seeker.Simulate();
            
            _losRate = Vector3.Cross(previousIrSourceDirection, seeker.IrSourceDirection) / Time.deltaTime;
        }

        protected override void UpdateGuidance() => SetGuidanceAcceleration(Vector3.Cross(_losRate, aeroBody.Velocity) * NavigationConstant);
    }
}