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
        private Vector2 _gimbalAngles;
        //degrees
        internal float Fov => fov;
        internal float FoR => foR;
        internal float AntennaAzimuth => _gimbalAngles.x;
        internal Quaternion MountRotation => _transform.rotation;
        internal Quaternion AntennaRotation => _transform.rotation * RadarMath.GetGimbalRotation(_gimbalAngles);
        
        [Header("Scan"), SerializeField] private Vector2[] scanZones =
        {
            new(20f, 11.5f),
            new(40f, 6.3f),
            new(80f, 3.6f),
            new(80f, 11.5f),
            new(130f, 2.3f),
            new(130f, 11.5f)
        };
        private bool _shouldChangeScanBar;
        private int _scanBar;
        private float _scanDirection = -1f;
        internal int ScanRangeIndex { get; private set; }
        //degrees
        internal Vector2 ScanCenter { get; private set; }
        internal Vector2 ScanZone => scanZones[ScanRangeIndex];
        private Vector2 ScanTravelBound => new(ScanZone.x - fov, ScanZone.y - fov);
        private int ScanBarCount => ScanTravelBound.y > 0f ? Mathf.CeilToInt(ScanTravelBound.y / (fov * 0.6f)) + 1 : 1;
        //s
        internal float ScanCycleDuration => gimbalSpeed > 0f ? (ScanTravelBound.x * ScanBarCount + ScanTravelBound.y * 2f) / gimbalSpeed : 0f;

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

        private void Awake() => SetScanCenter(ScanCenter);

        private void FixedUpdate() => Simulate();

        private void OnDisable()
        {
            _diagnostics.Clear();
            _gimbalAngles = Vector2.zero;
            ResetScan();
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
            Vector2 target = ClampGimbalAngles(GetScanTarget());
            _gimbalAngles = Vector2.MoveTowards(ClampGimbalAngles(_gimbalAngles),
                                                target,
                                                gimbalSpeed * Time.fixedDeltaTime);
            if (_gimbalAngles == target)
                AdvanceScan();
        }

        internal void CycleScanZone()
        {
            ScanRangeIndex = (ScanRangeIndex + 1) % scanZones.Length;
            ScanCenter = ClampScanCenter(ScanCenter);
            
            ResetScan();
        }

        internal void CenterScan() => SetScanCenter(Vector2.zero);

        internal void MoveScanCenter(Vector2 offset) => SetScanCenter(ScanCenter + offset);

        private void SetScanCenter(Vector2 center)
        {
            center = ClampScanCenter(center);
            if (ScanCenter == center)
                return;

            ScanCenter = center;
            ResetScan();
        }

        private Vector2 ClampScanCenter(Vector2 center)
        {
            Vector2 halfRange = ScanZone * 0.5f;
            float azimuth = Mathf.Clamp(center.x,
                                        -foR * 0.5f + halfRange.x,
                                        foR * 0.5f - halfRange.x), elevation = Mathf.Clamp(center.y,
                                                                                           minimumElevation + halfRange.y,
                                                                                           maximumElevation - halfRange.y);
            return new Vector2(azimuth, elevation);
        }

        private void ResetScan()
        {
            _returns.Clear();
            _shouldChangeScanBar = false;
            _scanBar = 0;
            _scanDirection = -1f;
        }

        private void AdvanceScan()
        {
            if (_shouldChangeScanBar && ScanBarCount > 1)
                _scanBar = (_scanBar + 1) % ScanBarCount;
            else
                _scanDirection = -_scanDirection;

            _shouldChangeScanBar = !_shouldChangeScanBar;
        }

        private Vector2 GetScanTarget()
        {
            Vector2 scanTravel = ScanTravelBound;
            float elevation = ScanBarCount > 1 ? Mathf.Lerp(-scanTravel.y * 0.5f,
                                                            scanTravel.y * 0.5f,
                                                            (float)_scanBar / (ScanBarCount - 1)) : 0f;
            return ScanCenter + new Vector2(_scanDirection * scanTravel.x * 0.5f, elevation);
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
            if (source.transform.IsChildOf(_rigidbody.transform))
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