using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Rocket : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private AeroBody aeroBody;
        [SerializeField] private RocketMotor rocketMotor;
        
        private void Start()
        {
            //Temporary forced ignition
            //rocketMotor.Ignite();
        }

        private void FixedUpdate()
        {
            if (!rocketMotor.Ignited)
                return;

            aeroBody.Throttle = aeroBody.PitchG = aeroBody.YawG = aeroBody.RollRate = 0f;
            aeroBody.Simulate(rocketMotor.Simulate());
        }
    }
}