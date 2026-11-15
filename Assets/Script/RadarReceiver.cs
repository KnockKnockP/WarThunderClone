using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RadarReceiver : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody _rigidbody = null;

        //degrees
        [Header("Antenna"), Range(0.01f, 179f), SerializeField] private float fov = 2.3f;
        //dBi
        [SerializeField] private float antennaGainDb = 37.4f;
        internal float Fov => fov;

        //m
        [Header("Range"), Min(0f), SerializeField] private float maximumRange = 370400f;
        internal float MaximumRange => maximumRange;

        //dB
        [Header("Receiver"), Min(0f), SerializeField] private float systemLossDb = 11.72f;
        //K
        [Min(0.01f), SerializeField] private float noiseTemperature = 600f;
        //dB
        [SerializeField] private float minimumSignalToNoiseRatioDb = 13f;
        //s
        [Min(0.000000001f), SerializeField] private float pulseDuration = 0.0000027f;
        [Min(1), SerializeField] private int pulseCount = 1024;

        [Header("Collision"), SerializeField] private LayerMask blockingMask = 0;

        private readonly List<RadarReturn> _returns = new();
        internal IReadOnlyList<RadarReturn> Returns => _returns;

        private void OnDisable() => ClearReturns();

        internal void Simulate(RadarTransmitter transmitter)
        {
            ClearReturns();
            if (!isActiveAndEnabled ||
                transmitter == null ||
                !transmitter.isActiveAndEnabled ||
                !transmitter.Transmitting)
                return;

            Vector3 origin = transform.position, velocity = _rigidbody.GetPointVelocity(origin);
            Quaternion rotation = transform.rotation;
            double timestamp = Time.fixedTimeAsDouble,
                   antennaGain = UnitConvertor.FromDecibels(antennaGainDb),
                   systemLoss = UnitConvertor.FromDecibels(systemLossDb),
                   noisePower = RadarMath.GetNoisePower(noiseTemperature, pulseDuration);

            foreach (RadarReflectionSource source in RadarReflectionSource.ActiveSources)
                if (source.isActiveAndEnabled && TryGetReturn(source,
                                                              transmitter,
                                                              origin,
                                                              rotation,
                                                              velocity,
                                                              timestamp,
                                                              antennaGain,
                                                              systemLoss,
                                                              noisePower,
                                                              out RadarReturn radarReturn))
                    _returns.Add(radarReturn);
        }

        internal void ClearReturns() => _returns.Clear();

        private bool TryGetReturn(RadarReflectionSource source,
                                  RadarTransmitter transmitter,
                                  Vector3 origin,
                                  Quaternion rotation,
                                  Vector3 velocity,
                                  double timestamp,
                                  double antennaGain,
                                  double systemLoss,
                                  double noisePower,
                                  out RadarReturn radarReturn)
        {
            radarReturn = default;
            if (source.transform.IsChildOf(_rigidbody.transform))
                return false;

            Vector3 position = source.Position, toSource = position - origin;
            float range = toSource.magnitude;
            if (range == 0f || range > maximumRange)
                return false;

            Vector3 direction = toSource / range;
            float angle = Vector3.Angle(rotation * Vector3.forward, direction);
            if (angle > fov * 0.5f)
                return false;

            double transmitGain = transmitter.GetAntennaGain(position);
            if (transmitGain <= 0d)
                return false;

            Vector3 transmitterPosition = transmitter.Position, toIlluminatedSource = position - transmitterPosition;
            float transmitRange = toIlluminatedSource.magnitude;
            double beamGain = RadarMath.GetBeamGain(angle, fov),
                   receivedPower = RadarMath.GetReceivedPower(transmitter.TransmitPower,
                                                              transmitGain,
                                                              antennaGain * beamGain,
                                                              transmitter.Wavelength,
                                                              source.GetRadarCrossSection(transmitterPosition),
                                                              transmitRange,
                                                              range,
                                                              systemLoss),
                   signalToNoiseRatio = RadarMath.GetSignalToNoiseRatio(receivedPower,
                                                                       noisePower,
                                                                       pulseCount),
                   detectionMarginDb = UnitConvertor.ToDecibels(signalToNoiseRatio) - minimumSignalToNoiseRatioDb;
            if (detectionMarginDb < 0d || Physics.Raycast(origin,
                                                          direction,
                                                          range,
                                                          blockingMask,
                                                          QueryTriggerInteraction.Ignore))
                return false;
            if (transmitterPosition != origin && Physics.Raycast(transmitterPosition,
                                                                 toIlluminatedSource / transmitRange,
                                                                 transmitRange,
                                                                 blockingMask,
                                                                 QueryTriggerInteraction.Ignore))
                return false;

            radarReturn = new RadarReturn
            {
                Source = source,
                Timestamp = timestamp,
                AntennaPosition = origin,
                AntennaRotation = rotation,
                Direction = direction,
                Range = range,
                RangeRate = Vector3.Dot(source.Velocity - velocity, direction),
                ReceivedPower = receivedPower,
                SignalToNoiseRatio = signalToNoiseRatio,
                DetectionMarginDb = detectionMarginDb
            };
            return true;
        }
    }
}