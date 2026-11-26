using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Agm88Contact
    {
        internal RadarTransmitter Transmitter { get; }
        internal RwrThreatAssessment Assessment { get; private set; }
        //Degrees
        internal Vector2 Angles { get; private set; }
        internal Vector3 WorldDirection { get; private set; }
        //W
        internal double ReceivedPower { get; private set; }
        internal double LastReceptionTime { get; private set; }
        internal bool IsReceiving { get; private set; }

        internal Agm88Contact(RadarTransmitter transmitter) => Transmitter = transmitter;

        internal void ClearReception() => IsReceiving = false;

        internal void Update(Vector2 angles,
                             Vector3 worldDirection,
                             double receivedPower,
                             RwrThreatAssessment assessment)
        {
            Angles = angles;
            WorldDirection = worldDirection;
            ReceivedPower = receivedPower;
            Assessment = assessment;
            LastReceptionTime = Time.fixedTimeAsDouble;
            IsReceiving = true;
        }
    }
}