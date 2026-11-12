using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RocketMotor : MonoBehaviour
    {
        [Min(0f), SerializeField] private float burnTime = 5.23f;
        private float _remainingBurnTime;
        internal bool Ignited { get; private set; }
        
        [Header("Motor"), Min(0f), SerializeField] private float thrust = 11832f;
        internal float Thrust => thrust;

        internal void Ignite()
        {
            if (Ignited)
                return;

            Ignited = true;
            _remainingBurnTime = burnTime;
        }

        internal float Simulate()
        {
            if (_remainingBurnTime <= 0f)
                return 0f;

            float currentBurnTime = Mathf.Min(_remainingBurnTime, Time.deltaTime);
            _remainingBurnTime -= currentBurnTime;
            return thrust * (currentBurnTime / Time.deltaTime);
        }
    }
}