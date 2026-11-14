using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Radar : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Transform _transform = null;
        [SerializeField] private Rigidbody _rigidbody = null;
        
        [Header("Antenna"), Range(0.01f, 179f), SerializeField] private float fov = 2.3f;
        [Range(0f, 179f), SerializeField] private float foR = 130f;
        [Range(-90f, 0f), SerializeField] private float minimumElevation = -76f;
        [Range(0f, 90f), SerializeField] private float maximumElevation = 54f;
        //degrees/s
        [Min(0f), SerializeField] private float gimbalSpeed = 80f;
        //TODO: Remove this debug SF
        [SerializeField] private Vector2 gimbalAngles = Vector2.zero;
        private Vector2 _gimbalAngles;
        internal Vector3? SlavedDirection { private get; set; }
        //degrees
        internal float BeamWidth => fov;
        internal float AzimuthFieldOfRegard => foR;
        internal float AntennaAzimuth => _gimbalAngles.x;
        internal Quaternion MountRotation => _transform.rotation;
        internal Quaternion AntennaRotation => _transform.rotation * RadarMath.GetGimbalRotation(_gimbalAngles);

        //m
        [Header("Range"), Min(0f), SerializeField] private float maximumRange = 370400f;

        //W
        [Header("Transmitter"), Min(0f), SerializeField] private float transmitPower = 10000f;
        //dBi
        [SerializeField] private float antennaGainDb = 37.4f;
        //m
        [Min(0.0001f), SerializeField] private float wavelength = 0.03f;
        //dB
        [Min(0f), SerializeField] private float systemLossDb = 11.72f;

        //K
        [Header("Receiver"), Min(0.01f), SerializeField] private float noiseTemperature = 600f;
        //dB
        [SerializeField] private float minimumSignalToNoiseRatioDb = 13f;
        //s
        [Min(0.000000001f), SerializeField] private float pulseDuration = 0.0000027f;
        [Min(1), SerializeField] private int pulseCount = 1024;
        //W
        internal double NoisePower => RadarMath.GetNoisePower(noiseTemperature, pulseDuration);

        [Header("Collision"), SerializeField] private LayerMask blockingMask = 0;

        //TODO: Remove diagnostics
        [Header("Diagnostics"), SerializeField] private bool collectDiagnostics = true;
        private readonly List<RadarReturn> _returns = new();
        private readonly List<RadarDiagnostic> _diagnostics = new();
        internal IReadOnlyList<RadarReturn> Returns => _returns;
        internal IReadOnlyList<RadarDiagnostic> Diagnostics => _diagnostics;
        
        private void FixedUpdate() => Simulate();

        private void OnDisable()
        {
            _returns.Clear();
            _diagnostics.Clear();
            _gimbalAngles = Vector2.zero;
        }

        internal void Simulate()
        {
            _returns.Clear();
            _diagnostics.Clear();
            if (!isActiveAndEnabled)
                return;

            UpdateGimbal();
            UpdateReturns();
        }

        private void UpdateGimbal()
        {
            Vector2 target = ClampGimbalAngles(GetCommandedAngles());
            _gimbalAngles = Vector2.MoveTowards(ClampGimbalAngles(_gimbalAngles),
                                                target,
                                                gimbalSpeed * Time.fixedDeltaTime);
        }

        private Vector2 GetCommandedAngles()
        {
            if (!SlavedDirection.HasValue || SlavedDirection.Value.sqrMagnitude == 0f)
                return gimbalAngles;

            Vector3 direction = Quaternion.Inverse(_transform.rotation) * SlavedDirection.Value.normalized;
            Vector2 angles = RadarMath.GetGimbalAngles(direction);
            
            //TODO: Maybe not use e notation
            if (direction.x * direction.x + direction.z * direction.z < 1e-12f)
                angles.x = _gimbalAngles.x;

            return angles;
        }

        private Vector2 ClampGimbalAngles(Vector2 angles) => new(Mathf.Clamp(angles.x,
                                                                             -foR * 0.5f,
                                                                             foR * 0.5f), Mathf.Clamp(angles.y,
                                                                                                      minimumElevation,
                                                                                                      maximumElevation));

        private void UpdateReturns()
        {
            Vector3 origin = _transform.position, velocity = _rigidbody.GetPointVelocity(origin);
            Quaternion rotation = AntennaRotation;
            double timestamp = Time.fixedTimeAsDouble,
                   antennaGain = UnitConvertor.FromDecibels(antennaGainDb),
                   systemLoss = UnitConvertor.FromDecibels(systemLossDb),
                   noisePower = NoisePower;

            foreach (RadarReflectionSource source in RadarReflectionSource.ActiveSources)
            {
                if (!source.isActiveAndEnabled)
                    continue;

                RadarDiagnostic diagnostic = EvaluateSource(source,
                                                            origin,
                                                            rotation,
                                                            velocity,
                                                            timestamp,
                                                            antennaGain,
                                                            systemLoss,
                                                            noisePower);
                if (collectDiagnostics)
                    _diagnostics.Add(diagnostic);
                if (diagnostic.RejectionReason == RadarRejectionReason.None)
                    _returns.Add(diagnostic.Return);
            }
        }

        //TODO: When removing diagnostics, just make it return bool with (out RadarReturn)
        private RadarDiagnostic EvaluateSource(RadarReflectionSource source,
                                               Vector3 origin,
                                               Quaternion rotation,
                                               Vector3 velocity,
                                               double timestamp,
                                               double antennaGain,
                                               double systemLoss,
                                               double noisePower)
        {
            Vector3 toSource = source.Position - origin;
            float range = toSource.magnitude;
            RadarReturn radarReturn = new()
            {
                Timestamp = timestamp,
                AntennaPosition = origin,
                AntennaRotation = rotation,
                Direction = range > 0f ? toSource / range : Vector3.zero,
                Range = range,
                DetectionMarginDb = double.NegativeInfinity
            };
            
            RadarDiagnostic radarDiagnostic = new()
            {
                Source = source,
                Return = radarReturn
            };
            if (source.transform.IsChildOf(_transform))
            {
                radarDiagnostic.RejectionReason = RadarRejectionReason.OwnAircraft;
                return radarDiagnostic;
            }
            if (range == 0f)
            {
                radarDiagnostic.RejectionReason = RadarRejectionReason.CoincidentPosition;
                return radarDiagnostic;
            }
            if (range > maximumRange)
            {
                radarDiagnostic.RejectionReason = RadarRejectionReason.OutOfRange;
                return radarDiagnostic;
            }

            radarDiagnostic.Angle = Vector3.Angle(rotation * Vector3.forward, radarReturn.Direction);
            if (radarDiagnostic.Angle > fov * 0.5f)
            {
                radarDiagnostic.RejectionReason = RadarRejectionReason.OutsideBeam;
                return radarDiagnostic;
            }

            radarDiagnostic.RadarCrossSection = source.GetRadarCrossSection(origin);
            
            double beamGain = RadarMath.GetBeamGain(radarDiagnostic.Angle, fov);
            radarReturn.RangeRate = Vector3.Dot(source.Velocity - velocity, radarReturn.Direction);
            radarReturn.ReceivedPower = RadarMath.GetReceivedPower(transmitPower,
                                                                   antennaGain * beamGain,
                                                                   wavelength,
                                                                   radarDiagnostic.RadarCrossSection,
                                                                   range,
                                                                   systemLoss);
            radarReturn.SignalToNoiseRatio = RadarMath.GetSignalToNoiseRatio(radarReturn.ReceivedPower,
                                                                             noisePower,
                                                                             pulseCount);
            radarReturn.DetectionMarginDb = UnitConvertor.ToDecibels(radarReturn.SignalToNoiseRatio) - minimumSignalToNoiseRatioDb;
            radarDiagnostic.Return = radarReturn;
            if (radarReturn.DetectionMarginDb < 0d)
                radarDiagnostic.RejectionReason = RadarRejectionReason.WeakSignal;
            else if (Physics.Raycast(origin,
                                     radarReturn.Direction,
                                     range,
                                     blockingMask,
                                     QueryTriggerInteraction.Ignore))
                radarDiagnostic.RejectionReason = RadarRejectionReason.Obstructed;

            return radarDiagnostic;
        }
    }
}