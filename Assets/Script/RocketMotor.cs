using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RocketMotor : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;

        //s
        [Min(0f), SerializeField] private float burnTime = 5.23f,
                                                sustainTime = 0f,
                                                ignitionDelay = 0f;
        private float _remainingBurnTime,
                      _remainingSustainTime,
                      _remainingIgnitionDelay;
        internal bool Ignited { get; private set; }
        
        //N
        [Header("Motor"), Min(0f), SerializeField] private float thrust = 11832f;
        [Min(0f), SerializeField] private float sustainThrust = 0f;
        internal float Thrust => thrust;
        
        // m^2
        [Header("Ambient Pressure"), Min(0f), SerializeField] private float nozzleExitArea = 0f;
        //Pa
        [Min(0f), SerializeField] private float referencePressure = 101325f;

        //kg
        [Header("Propellant"), Min(0f), SerializeField] private float fuelMass = 0f, sustainFuelMass = 0f;

        private static float GetConsumedFuel(float fuelMass,
                                             float burnTime,
                                             float elapsed) => burnTime > 0f ? fuelMass * elapsed / burnTime : 0f;

        internal void Ignite()
        {
            if (Ignited)
                return;

            Ignited = true;
            _remainingBurnTime = burnTime;
            _remainingSustainTime = sustainTime;
            _remainingIgnitionDelay = ignitionDelay;
        }

        internal float Simulate()
        {
            if (!Ignited || Time.deltaTime <= 0f)
                return 0f;

            float delayTime = Mathf.Min(_remainingIgnitionDelay, Time.deltaTime), availableTime = Time.deltaTime - delayTime;
            _remainingIgnitionDelay -= delayTime;
            
            float currentBurnTime = Mathf.Min(_remainingBurnTime, availableTime), currentSustainTime = Mathf.Min(_remainingSustainTime, availableTime - currentBurnTime);
            _remainingBurnTime -= currentBurnTime;
            _remainingSustainTime -= currentSustainTime;
            ConsumeFuel(currentBurnTime, currentSustainTime);
            
            float pressureThrust = nozzleExitArea > 0f ? nozzleExitArea * (referencePressure - Atmosphere.GetPressure(rigidbody.position.y)) : 0f;
            return (Mathf.Max(0f, thrust + pressureThrust) * currentBurnTime + Mathf.Max(0f, sustainThrust + pressureThrust) * currentSustainTime) / Time.deltaTime;
        }

        private void ConsumeFuel(float currentBurnTime, float currentSustainTime)
        {
            if (rigidbody == null || (fuelMass <= 0f && sustainFuelMass <= 0f))
                return;

            float consumedFuel = GetConsumedFuel(fuelMass,
                                                 burnTime,
                                                 currentBurnTime) + GetConsumedFuel(sustainFuelMass,
                                                                                    sustainTime,
                                                                                    currentSustainTime);
            rigidbody.mass = Mathf.Max(0.001f, rigidbody.mass - consumedFuel);
        }
    }
}