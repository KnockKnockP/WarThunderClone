using UnityEngine;

namespace WarThunderClone
{
    internal class Rocket : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] protected AeroBody aeroBody;
        [SerializeField] private RocketMotor rocketMotor;

        private float _motorThrust;

        internal void IgniteMotor() => rocketMotor.Ignite();

        protected virtual void FixedUpdate()
        {
            _motorThrust = rocketMotor.Simulate();
            UpdateGuidance();
            
            if (!rocketMotor.Ignited)
                return;
            
            aeroBody.Simulate(_motorThrust);
        }
        
        protected virtual void UpdateGuidance() => aeroBody.Throttle = aeroBody.PitchG = aeroBody.YawG = aeroBody.RollRate = 0f;
        
        protected void SetGuidanceAcceleration(Vector3 acceleration)
        {
            Vector3 velocity = aeroBody.Velocity;
            if (velocity.sqrMagnitude < 1f)
                return;
            
            Vector3 aerodynamicAcceleration = Vector3.ProjectOnPlane(acceleration - Physics.gravity - aeroBody.GetThrustAcceleration(_motorThrust), velocity.normalized), localAcceleration = aeroBody.transform.InverseTransformDirection(aerodynamicAcceleration);
            float gravity = Physics.gravity.magnitude;
            
            aeroBody.PitchG = localAcceleration.y / gravity;
            aeroBody.YawG = localAcceleration.x / gravity;
        }
    }
}