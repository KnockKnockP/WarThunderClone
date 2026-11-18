using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RwrContact
    {
        internal RadarTransmitter Transmitter { get; }
        internal RadarFamily Family { get; private set; }
        internal RadarBand Band { get; private set; }
        internal RadarEmissionState EmissionState { get; private set; }
        internal RwrThreatAssessment Assessment { get; private set; }
        internal Vector2 Direction { get; private set; }
        internal double ReceivedPower { get; private set; }
        internal double LastReceptionTime { get; private set; }

        internal RwrContact(RadarTransmitter transmitter) => Transmitter = transmitter;

        internal void Update(Vector2 direction,
                             double receivedPower,
                             RadarEmissionState emissionState,
                             RwrThreatAssessment assessment)
        {
            Family = Transmitter.Family;
            Band = Transmitter.Band;
            EmissionState = emissionState;
            Assessment = assessment;
            Direction = direction;
            ReceivedPower = receivedPower;
            LastReceptionTime = Time.fixedTimeAsDouble;
        }
    }
}