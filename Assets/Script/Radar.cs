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

        //degrees
        [Header("Acquisition"), Range(0.01f, 179f), SerializeField] private float acquisitionAngle = 5f;
        //m
        [Min(0.01f), SerializeField] private float acquisitionRangeGate = 1000f,
        //s
                                                   acquisitionDuration = 1f;
        private RadarReturn _acquisitionReturn;
        private bool _acquisitionAligned;
        //s
        private float _acquisitionElapsed, _acquisitionTimeLimit;
        private Vector2 AcquisitionTravel => Vector2.one * acquisitionAngle;
        private int AcquisitionBarCount => Mathf.CeilToInt(AcquisitionTravel.y / (fov * 0.6f)) + 1;
        internal RadarMode Mode { get; private set; }
        internal RadarReturn? AcquiredReturn { get; private set; }

        //degrees
        [Header("Tracking"), Range(0.01f, 179f), SerializeField] private float trackingAngle = 2.3f;
        //m
        [Min(0.01f), SerializeField] private float trackingRangeGate = 100f;
        //s
        [Min(0f), SerializeField] private float trackMemoryTime = 5f;
        //m/s
        private Vector3 _trackVelocity;
        //s
        private float _trackElapsed;
        private Vector3 PredictedTrackPosition => AcquiredReturn.Value.Position + _trackVelocity * _trackElapsed;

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
            BreakLock();
        }

        internal void Simulate()
        {
            _returns.Clear();
            _diagnostics.Clear();
            if (!isActiveAndEnabled)
                return;

            if (Mode == RadarMode.Stt)
                _trackElapsed += Time.fixedDeltaTime;

            UpdateGimbal();
            UpdateReturns();
            if (Mode == RadarMode.Acquiring)
                UpdateAcquisition();
            else if (Mode == RadarMode.Stt)
                UpdateTracking();
        }

        private void UpdateGimbal()
        {
            if (Mode == RadarMode.Stt)
            {
                MoveGimbal(GetAnglesToPosition(PredictedTrackPosition));
                return;
            }

            if (!MoveGimbal(GetScanAngles()))
                return;

            if (Mode == RadarMode.Ltws)
                AdvanceScan(ScanBarCount);
            else if (Mode == RadarMode.Acquiring)
            {
                if (_acquisitionAligned)
                    AdvanceScan(AcquisitionBarCount);
                else
                {
                    _acquisitionAligned = true;
                    ResetScan();
                }
            }
        }

        private bool MoveGimbal(Vector2 angles)
        {
            Vector2 target = ClampGimbalAngles(angles);
            _gimbalAngles = Vector2.MoveTowards(ClampGimbalAngles(_gimbalAngles),
                                                target,
                                                gimbalSpeed * Time.fixedDeltaTime);
            return _gimbalAngles == target;
        }

        private Vector2 GetScanAngles()
        {
            if (Mode == RadarMode.Ltws)
                return GetRasterTarget(ScanCenter,
                                       ScanTravelBound,
                                       ScanBarCount);
            Vector2 center = GetAnglesToPosition(_acquisitionReturn.Position);
            return _acquisitionAligned ? GetRasterTarget(center,
                                                         AcquisitionTravel,
                                                         AcquisitionBarCount) : center;
        }

        internal bool TryAcquire(RadarReturn radarReturn)
        {
            if (Mode != RadarMode.Ltws ||
                !isActiveAndEnabled ||
                gimbalSpeed <= 0f ||
                radarReturn.Range <= 0f ||
                Time.timeAsDouble - radarReturn.Timestamp > ScanCycleDuration + 1d)
                return false;

            Vector2 angles = GetAnglesToPosition(radarReturn.Position);
            if (!IsWithinGimbalLimits(angles))
                return false;

            //TODO: Merge reusable code with BreakLock()
            _acquisitionReturn = radarReturn;
            _acquisitionAligned = false;
            _acquisitionElapsed = 0f;
            _acquisitionTimeLimit = acquisitionDuration + Vector2.Distance(_gimbalAngles, angles) / gimbalSpeed;
            AcquiredReturn = null;
            Mode = RadarMode.Acquiring;
            ResetScan();
            return true;
        }

        internal void BreakLock()
        {
            //TODO: This is the code I was talking about above.
            Mode = RadarMode.Ltws;
            AcquiredReturn = null;
            _acquisitionReturn = default;
            _acquisitionAligned = false;
            _acquisitionElapsed = 0f;
            _trackVelocity = Vector3.zero;
            _trackElapsed = 0f;
            ResetScan();
        }

        private void UpdateAcquisition()
        {
            _acquisitionElapsed += Time.fixedDeltaTime;
            RadarReturn? radarReturn = GetBestReturn(_acquisitionReturn.Position,
                                                     acquisitionAngle,
                                                     acquisitionRangeGate);
            if (radarReturn.HasValue)
            {
                AcquiredReturn = radarReturn;
                _trackVelocity = Vector3.zero;
                _trackElapsed = 0f;
                Mode = RadarMode.Stt;
            }
            else if (_acquisitionElapsed >= _acquisitionTimeLimit)
                BreakLock();
        }

        private void UpdateTracking()
        {
            RadarReturn? radarReturn = GetBestReturn(PredictedTrackPosition,
                                                     trackingAngle,
                                                     trackingRangeGate);
            if (radarReturn.HasValue)
            {
                _trackVelocity = (radarReturn.Value.Position - AcquiredReturn.Value.Position) / _trackElapsed;
                AcquiredReturn = radarReturn;
                _trackElapsed = 0f;
            }
            else if (_trackElapsed >= trackMemoryTime)
                BreakLock();
        }

        private RadarReturn? GetBestReturn(Vector3 position,
                                           float angle,
                                           float rangeGate)
        {
            float bestScore = float.PositiveInfinity;
            RadarReturn? bestReturn = null;
            foreach (RadarReturn radarReturn in _returns)
            {
                float score = GetReturnScore(radarReturn,
                                             position,
                                             angle,
                                             rangeGate);
                if (score >= bestScore)
                    continue;

                bestScore = score;
                bestReturn = radarReturn;
            }

            return bestReturn;
        }

        private float GetReturnScore(RadarReturn radarReturn,
                                     Vector3 position,
                                     float fullAngle,
                                     float rangeGate)
        {
            Vector3 toPosition = position - _transform.position;
            float halfAngle = fullAngle * 0.5f,
                  angle = Vector3.Angle(toPosition, radarReturn.Direction),
                  rangeDifference = Mathf.Abs(radarReturn.Range - toPosition.magnitude);
            if (angle > halfAngle ||
                rangeDifference > rangeGate ||
                !IsWithinGimbalLimits(GetAnglesToPosition(radarReturn.Position)))
                return float.PositiveInfinity;

            float angleRatio = angle / halfAngle, rangeRatio = rangeDifference / rangeGate;
            return angleRatio * angleRatio + rangeRatio * rangeRatio;
        }

        internal void CycleScanZone()
        {
            if (Mode != RadarMode.Ltws)
                return;

            ScanRangeIndex = (ScanRangeIndex + 1) % scanZones.Length;
            ScanCenter = ClampScanCenter(ScanCenter);
            
            ResetScan();
        }

        internal void CenterScan() => SetScanCenter(Vector2.zero);

        internal void MoveScanCenter(Vector2 offset) => SetScanCenter(ScanCenter + offset);

        private void SetScanCenter(Vector2 center)
        {
            if (Mode != RadarMode.Ltws)
                return;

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

        private void AdvanceScan(int barCount)
        {
            if (_shouldChangeScanBar && barCount > 1)
                _scanBar = (_scanBar + 1) % barCount;
            else
                _scanDirection = -_scanDirection;

            _shouldChangeScanBar = !_shouldChangeScanBar;
        }

        private Vector2 GetRasterTarget(Vector2 center,
                                       Vector2 travel,
                                       int barCount)
        {
            float elevation = barCount > 1 ? Mathf.Lerp(-travel.y * 0.5f,
                                                       travel.y * 0.5f,
                                                       (float)_scanBar / (barCount - 1)) : 0f;
            return center + new Vector2(_scanDirection * travel.x * 0.5f, elevation);
        }

        private Vector2 GetAnglesToPosition(Vector3 position) => RadarMath.GetGimbalAngles(Quaternion.Inverse(_transform.rotation) * (position - _transform.position));

        private bool IsWithinGimbalLimits(Vector2 angles) => Mathf.Abs(angles.x) <= foR * 0.5f && angles.y >= minimumElevation && angles.y <= maximumElevation;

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
                Source = source,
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