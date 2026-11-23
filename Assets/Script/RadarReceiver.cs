using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RadarReceiver : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody _rigidbody = null;
        internal Transform Owner => _rigidbody.transform;

        //degrees
        [Header("Antenna"), Range(0.01f, 179f), SerializeField] private float fov = 2.3f;
        //dBi
        [SerializeField] private float antennaGainDb = 37.4f;
        internal float Fov => fov;

        //m
        [Header("Range"), Min(0f), SerializeField] private float maximumRange = 370400f;

        //dB
        [Header("Receiver"), Min(0f), SerializeField] private float systemLossDb = 11.72f;
        //K
        [Min(0.01f), SerializeField] private float noiseTemperature = 600f;
        //s
        [Min(0.000000001f), SerializeField] private float pulseDuration = 0.0000027f;
        [Min(1), SerializeField] private int pulseCount = 1024;

        //m/s
        internal float RadialVelocityGate
        {
            get
            {
                const float radialVelocityGate = 50f;
                return radialVelocityGate;
            }
        }

        [Header("Collision"), SerializeField] private LayerMask blockingMask = 0;

        private readonly List<RadarReturn> _returns = new(), _pulseReturns = new();
        internal IReadOnlyList<RadarReturn> Returns => _returns;
        internal IReadOnlyList<RadarReturn> PulseReturns => _pulseReturns;

        private void OnDisable() => ClearReturns();

        internal void Simulate(RadarTransmitter transmitter,
                               Iff? iffToScanFor = null,
                               bool collectPulseReturns = false)
        {
            ClearReturns();
            bool canSimulate = isActiveAndEnabled &&
                               transmitter != null &&
                               transmitter.IsEmitting;
            if (!canSimulate)
                return;

            Vector3 origin = transform.position, velocity = _rigidbody.GetPointVelocity(origin);
            Quaternion rotation = transform.rotation;
            double timestamp = Time.fixedTimeAsDouble,
                   antennaGain = UnitConvertor.FromDecibels(antennaGainDb),
                   systemLoss = UnitConvertor.FromDecibels(systemLossDb),
                   noisePower = RadarMath.GetNoisePower(noiseTemperature, pulseDuration);

            foreach (RadarReflectionSource source in RadarReflectionSource.ActiveSources)
            {
                if (iffToScanFor.HasValue && !source.MatchesIff(iffToScanFor.Value))
                    continue;

                if (!TryGetReturn(source,
                                  transmitter,
                                  origin,
                                  rotation,
                                  velocity,
                                  timestamp,
                                  antennaGain,
                                  systemLoss,
                                  noisePower,
                                  out RadarReturn radarReturn,
                                  out bool filteredByDoppler))
                    continue;

                if (collectPulseReturns)
                    _pulseReturns.Add(radarReturn);
                
                if (!filteredByDoppler)
                    _returns.Add(radarReturn);
            }
        }

        internal void ClearReturns()
        {
            _returns.Clear();
            _pulseReturns.Clear();
        }

        internal void ReplaceTarget(RadarReflectionSource previous, RadarReflectionSource replacement)
        {
            for (int i = 0; i < _returns.Count; i++)
                _returns[i] = _returns[i].WithReplacedSource(previous, replacement);
            
            for (int i = 0; i < _pulseReturns.Count; i++)
                _pulseReturns[i] = _pulseReturns[i].WithReplacedSource(previous, replacement);
        }

        private bool TryGetReturn(RadarReflectionSource source,
                                  RadarTransmitter transmitter,
                                  Vector3 origin,
                                  Quaternion rotation,
                                  Vector3 velocity,
                                  double timestamp,
                                  double antennaGain,
                                  double systemLoss,
                                  double noisePower,
                                  out RadarReturn radarReturn,
                                  out bool filteredByDoppler)
        {
            radarReturn = default;
            filteredByDoppler = false;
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

            if (!transmitter.TryIlluminate(position, out double transmitGain))
                return false;

            Vector3 transmitterPosition = transmitter.Position, toIlluminatedSource = position - transmitterPosition;
            float transmitRange = toIlluminatedSource.magnitude;
            const float minimumSignalToNoiseRatioDb = 13f;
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
            if (detectionMarginDb < 0d)
                return false;

            bool isOccluded = Physics.Raycast(origin,
                                              direction,
                                              range,
                                              blockingMask,
                                              QueryTriggerInteraction.Ignore);
            if (isOccluded)
                return false;

            Vector3 sourceVelocity = source.Velocity;
            float radialVelocity = Vector3.Dot(sourceVelocity, toIlluminatedSource / transmitRange);
            const float minimumRadialSpeed = 30f;
            filteredByDoppler = Mathf.Abs(radialVelocity) < minimumRadialSpeed;

            radarReturn = new RadarReturn
            {
                Source = source,
                Timestamp = timestamp,
                AntennaPosition = origin,
                AntennaRotation = rotation,
                Direction = direction,
                Range = range,
                RangeRate = Vector3.Dot(sourceVelocity - velocity, direction),
                RadialVelocity = radialVelocity,
                ReceivedPower = receivedPower,
                SignalToNoiseRatio = signalToNoiseRatio,
                DetectionMarginDb = detectionMarginDb
            };
            return true;
        }
    }
}