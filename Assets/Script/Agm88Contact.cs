using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Agm88Contact
    {
        internal RadarTransmitter Transmitter { get; }
        internal RwrThreatAssessment Assessment { get; private set; }
        internal Vector3 WorldDirection { get; private set; }
        internal double LastReceptionTime { get; private set; }
        internal bool IsReceiving { get; private set; }

        internal Agm88Contact(RadarTransmitter transmitter) => Transmitter = transmitter;

        internal void ClearReception() => IsReceiving = false;

        internal void Update(Vector3 worldDirection, RwrThreatAssessment assessment)
        {
            WorldDirection = worldDirection;
            Assessment = assessment;
            LastReceptionTime = Time.fixedTimeAsDouble;
            IsReceiving = true;
        }
    }
}