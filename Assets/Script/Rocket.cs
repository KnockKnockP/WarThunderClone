using UnityEngine;

namespace WarThunderClone
{
    internal class Rocket : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] protected AeroBody aeroBody;
        [SerializeField] private RocketMotor rocketMotor;

        protected float MotorThrust { get; private set; }

        protected virtual void FixedUpdate()
        {
            MotorThrust = rocketMotor.Simulate();
            UpdateFlightControls();
            
            //if (!rocketMotor.Ignited)
            //    return;
            
            aeroBody.Simulate(MotorThrust);
        }
        
        internal void IgniteMotor() => rocketMotor.Ignite();
        
        protected virtual void UpdateFlightControls() => aeroBody.Throttle = aeroBody.PitchG = aeroBody.YawG = aeroBody.RollRate = 0f;
    }
}