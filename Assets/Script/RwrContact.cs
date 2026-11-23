using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RwrContact
    {
        private RadarTransmitter Transmitter { get; }
        private RadarFamily Family { get; set; }
        private RadarBand Band { get; set; }
        private RadarEmissionState EmissionState { get; set; }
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