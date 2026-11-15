using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RocketMotor : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;

        //s
        [Min(0f), SerializeField] private float burnTime = 5.23f, sustainTime = 0f;
        private float _remainingBurnTime, _remainingSustainTime;
        internal bool Ignited { get; private set; }
        
        //N
        [Header("Motor"), Min(0f), SerializeField] private float thrust = 11832f;
        [Min(0f), SerializeField] private float sustainThrust = 0f;
        internal float Thrust => thrust;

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
        }

        internal float Simulate() => Simulate(Time.deltaTime);

        internal float Simulate(float deltaTime)
        {
            if (!Ignited || deltaTime <= 0f)
                return 0f;

            float currentBurnTime = Mathf.Min(_remainingBurnTime, deltaTime), currentSustainTime = Mathf.Min(_remainingSustainTime, deltaTime - currentBurnTime);
            _remainingBurnTime -= currentBurnTime;
            _remainingSustainTime -= currentSustainTime;
            ConsumeFuel(currentBurnTime, currentSustainTime);
            return (thrust * currentBurnTime + sustainThrust * currentSustainTime) / deltaTime;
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