using UnityEngine;

namespace WarThunderClone
{
    internal class IrMissile : Rocket
    {
        //TODO: More research on this
        private const float NavigationConstant = 3f;

        [Header("Dependencies"), SerializeField] private IrSeeker seeker;
        
        //m
        [Header("Missile"), SerializeField] private float proxmityFuze = 9f;
        
        protected IrSeeker Seeker => seeker;

        protected override void FixedUpdate()
        {
            base.FixedUpdate();
            
            //guidance delay
            //check for proxy
        }

        protected override void UpdateGuidance()
        {
            base.UpdateGuidance();

            Vector3 previousIrSourceDirection = seeker.IrSourceDirection;
            seeker.Simulate();
            //if (!seeker.HasIrSource)
            //    return;

            Vector3 losRate = Vector3.Cross(previousIrSourceDirection, seeker.IrSourceDirection) / Time.deltaTime;
            SetGuidanceAcceleration(Vector3.Cross(losRate, aeroBody.Velocity) * NavigationConstant);
        }
    }
}