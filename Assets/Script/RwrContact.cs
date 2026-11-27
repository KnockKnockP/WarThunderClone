using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RwrContact
    {
        internal RwrThreatAssessment Assessment { get; private set; }
        internal Vector2 Direction { get; private set; }
        internal double ReceivedPower { get; private set; }
        internal double LastReceptionTime { get; private set; }

        internal void Update(Vector2 direction,
                             double receivedPower,
                             RwrThreatAssessment assessment)
        {
            Assessment = assessment;
            Direction = direction;
            ReceivedPower = receivedPower;
            LastReceptionTime = Time.fixedTimeAsDouble;
        }
    }
}