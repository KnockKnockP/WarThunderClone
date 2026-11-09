using UnityEngine;

namespace WarThunderClone
{
    internal class IrMissile : Missile
    {
        [Header("Dependencies"), SerializeField] private IrSeeker seeker;
        
        //s
        [Header("Proportional Navigation"), Min(0f), SerializeField] private float filterTime = 0.05f;
        
        private Vector3 _losRate;

        //protected IrSeeker Seeker => seeker;

        protected override void UpdateSensor()
        {
            Vector3 previousIrSourceDirection = seeker.IrSourceDirection;
            seeker.Simulate();
            
            Vector3 newLosRate = Vector3.Cross(previousIrSourceDirection, seeker.IrSourceDirection) / Time.deltaTime;
            _losRate = Vector3.Lerp(_losRate,
                                    newLosRate,
                                    1f - Mathf.Exp(-Time.deltaTime / filterTime));
            
            //_losRate = Vector3.Cross(previousIrSourceDirection, seeker.IrSourceDirection) / Time.deltaTime;
        }

        protected override void UpdateGuidance() => SetGuidanceAcceleration(Vector3.Cross(_losRate, aeroBody.Velocity) * pnValue);
    }
}