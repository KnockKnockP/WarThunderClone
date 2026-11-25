using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Agm88Script : Missile
    {
        [Header("Dependencies"), SerializeField] private Agm88Seeker seeker = null;
        internal Agm88Seeker Seeker => seeker;

        protected override void UpdateSensor() => seeker.Simulate();
    }
}