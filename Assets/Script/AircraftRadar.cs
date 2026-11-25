using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftRadar : MonoBehaviour, IMissileDataLinkSource
    {
        private const float ScanBarSpacingFraction = 0.6f;

        [Header("Dependencies"), SerializeField] private Transform _transform = null;
        [SerializeField] private RadarTransmitter transmitter = null;
        [SerializeField] private RadarReceiver receiver = null;
        internal RadarTransmitter Transmitter => transmitter;

        [Header("IFF"), SerializeField] private Iff iffToScanFor = Iff.Redfor;
        
        [Header("Antenna"), Range(0f, 179f), SerializeField] private float foR = 130f;
        [Range(-90f, 0f), SerializeField] private float minimumElevation = -76f;
        [Range(0f, 90f), SerializeField] private float maximumElevation = 54f;
        //degrees/s
        [Min(0f), SerializeField] private float gimbalSpeed = 80f;
        private Vector2 _gimbalAngles;
        //degrees
        private float Fov => receiver.Fov;
        private Quaternion AntennaRotation => _transform.rotation * RadarMath.GetGimbalRotation(_gimbalAngles);
        internal float FoR => foR;
        internal Quaternion MountRotation => _transform.rotation;
        
        [Header("Scan"), SerializeField] private Vector2[] scanZones =
        {
            new(20f, 11.5f),
            new(40f, 6.3f),
            new(80f, 3.6f),
            new(80f, 11.5f),
            new(130f, 2.3f),
            new(130f, 11.5f)
        };
        //m
        [Min(1f), SerializeField] private float[] displayRanges =
        {
            9260f,
            18520f,
            37040f,
            92600f,
            185200f,
            370400f
        };
        [Min(0), SerializeField] private int displayRangeIndex = 4;
        internal float DisplayRange => displayRanges[displayRangeIndex];
        internal bool CanDecreaseDisplayRange => displayRangeIndex > 0;
        internal bool CanIncreaseDisplayRange => displayRangeIndex < displayRanges.Length - 1;

        private bool _shouldChangeScanBar;
        private int _scanBar;
        private float _scanDirection = -1f;
        internal int ScanRangeIndex { get; private set; }
        //degrees
        internal Vector2 ScanCenter { get; private set; }
        internal Vector2 ScanZone => scanZones[ScanRangeIndex];
        private Vector2 ScanTravelBound => new(ScanZone.x - Fov, ScanZone.y - Fov);
        private int ScanBarCount => ScanTravelBound.y > 0f ? Mathf.CeilToInt(ScanTravelBound.y / (Fov * ScanBarSpacingFraction)) + 1 : 1;
        //s
        private float ScanCycleDuration => gimbalSpeed > 0f ? (ScanTravelBound.x * ScanBarCount + ScanTravelBound.y * 2f) / gimbalSpeed : 0f;
        internal float ReturnLifetime => ScanCycleDuration + 1f;

        //degrees
        [Header("Acquisition"), Range(0.01f, 179f), SerializeField] private float acquisitionAngle = 5f;
        //s
        [Min(0.01f), SerializeField] private float acquisitionDuration = 1f;
        private RadarReturn _acquisitionReturn;
        private bool _acquisitionAligned;
        //s
        private float _acquisitionElapsed, _acquisitionTimeLimit;
        private Vector2 AcquisitionTravel => Vector2.one * acquisitionAngle;
        private int AcquisitionBarCount => Mathf.CeilToInt(AcquisitionTravel.y / (Fov * ScanBarSpacingFraction)) + 1;
        internal RadarMode Mode { get; private set; }
        internal RadarReturn? AcquiredReturn { get; private set; }
        private RadarTrackMode TrackingMode { get; set; }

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

        internal IReadOnlyList<RadarReturn> Returns => receiver.Returns;
        internal RadarReturn? SelectedReturn { get; private set; }

        [Header("Datalink"), SerializeField] private LayerMask dataLinkBlockingMask = 0;
        //s
        internal static float DataLinkInterval => 0.2f;
        private readonly List<RadarMissileLink> _missileLinks = new();
        private readonly List<SemiActiveRadarMissile> _semiActiveMissiles = new();
        private readonly HashSet<RadarReflectionSource> _illuminationTargets = new();
        private int _missileNumber;
        internal int DataLinkGeneration { get; private set; }
        internal IReadOnlyList<RadarMissileLink> MissileLinks => _missileLinks;

        bool IRadarFireControl.IsActive => this != null && isActiveAndEnabled;
        RadarTransmitter IRadarFireControl.Transmitter => Transmitter;
        float IMissileDataLinkSource.ReturnLifetime => ReturnLifetime;
        RadarReturn? IRadarFireControl.TrackedReturn => this != null &&
                                                        isActiveAndEnabled &&
                                                        Mode == RadarMode.Stt ? AcquiredReturn : null;
        int IMissileDataLinkSource.DataLinkGeneration => DataLinkGeneration;
        float IMissileDataLinkSource.DataLinkInterval => DataLinkInterval;

        void IMissileDataLinkSource.RegisterMissileLink(MissileDataLink dataLink) => RegisterMissileLink(dataLink);

        void IRadarFireControl.AddSemiActiveMissile(SemiActiveRadarMissile missile) => AddSemiActiveMissile(missile);

        void IMissileDataLinkSource.UnregisterMissileLink(MissileDataLink dataLink) => UnregisterMissileLink(dataLink);

        bool IMissileDataLinkSource.CanSendDataLink(RadarMissile missile) => CanSendDataLink(missile);

        bool IRadarFireControl.TryGetLaunchReturn(out RadarReturn radarReturn) => TryGetLaunchReturn(out radarReturn);

        private void Awake() => SetScanCenter(ScanCenter);

        private void OnEnable() => transmitter.State = RadarEmissionState.Search;

        private void FixedUpdate() => Simulate();

        private void OnDisable()
        {
            transmitter.State = RadarEmissionState.Off;
            _gimbalAngles = Vector2.zero;
            receiver.transform.rotation = AntennaRotation;
            BreakLock();
            ClearSelection();
        }

        private void OnDestroy()
        {
            _semiActiveMissiles.Clear();
            _missileLinks.Clear();
        }

        private void Simulate()
        {
            if (SelectedReturn.HasValue && !IsReturnValid(SelectedReturn.Value))
                ClearSelection();

            if (Mode == RadarMode.Stt)
                _trackElapsed += Time.fixedDeltaTime;

            UpdateGimbal();
            transmitter.SimulateIllumination(receiver.Owner, GetSemiActiveLaunchTargets());
            receiver.Simulate(transmitter,
                              iffToScanFor,
                              Mode == RadarMode.Stt);
            
            if (Mode == RadarMode.Acquiring)
                UpdateAcquisition();
            else if (Mode == RadarMode.Stt)
                UpdateTracking();

            UpdateMissileLinks();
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
            receiver.transform.rotation = AntennaRotation;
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

        internal void ClearMissileLinks()
        {
            _missileLinks.Clear();
            ++DataLinkGeneration;
        }

        internal void RegisterMissileLink(MissileDataLink dataLink)
        {
            if (!dataLink.IsOpen(this))
                return;

            foreach (RadarMissileLink link in _missileLinks)
                if (link.DataLink == dataLink)
                    return;

            _missileLinks.Add(new RadarMissileLink(dataLink, ++_missileNumber));
        }

        internal void AddSemiActiveMissile(SemiActiveRadarMissile missile) => _semiActiveMissiles.Add(missile);

        internal void ReplaceTarget(RadarReflectionSource previous, RadarReflectionSource replacement)
        {
            AcquiredReturn = AcquiredReturn?.WithReplacedSource(previous, replacement);
            SelectedReturn = SelectedReturn?.WithReplacedSource(previous, replacement);
            _acquisitionReturn = _acquisitionReturn.WithReplacedSource(previous, replacement);
            
            receiver.ReplaceTarget(previous, replacement);
        }

        private HashSet<RadarReflectionSource> GetSemiActiveLaunchTargets()
        {
            _illuminationTargets.Clear();
            _semiActiveMissiles.RemoveAll(missile => missile == null || !missile.NeedsIllumination);
            if (Mode != RadarMode.Stt)
                return _illuminationTargets;

            foreach (SemiActiveRadarMissile missile in _semiActiveMissiles)
                if (missile.IlluminationTarget != null)
                    _illuminationTargets.Add(missile.IlluminationTarget);

            return _illuminationTargets;
        }

        internal void UnregisterMissileLink(MissileDataLink dataLink)
        {
            for (int i = _missileLinks.Count - 1; i >= 0; i--)
                if (_missileLinks[i].DataLink == dataLink)
                    _missileLinks.RemoveAt(i);
        }

        internal bool CanSendDataLink(RadarMissile missile)
        {
            bool canTransmit = isActiveAndEnabled && transmitter.IsEmitting;
            if (!canTransmit)
                return false;

            bool isOccluded = Physics.Linecast(transmitter.Position,
                                               missile.transform.position,
                                               dataLinkBlockingMask,
                                               QueryTriggerInteraction.Ignore);
            return !isOccluded;
        }

        private void UpdateMissileLinks()
        {
            for (int i = _missileLinks.Count - 1; i >= 0; i--)
            {
                RadarMissileLink link = _missileLinks[i];
                bool hasLinkSource = link.DataLink != null && link.Source != null;
                if (!hasLinkSource || !link.DataLink.IsOpen(this))
                {
                    _missileLinks.RemoveAt(i);
                    continue;
                }

                RadarReturn? latest = null;
                if (Mode == RadarMode.Stt && AcquiredReturn?.Source == link.Source)
                    latest = AcquiredReturn;

                foreach (RadarReturn radarReturn in receiver.Returns)
                {
                    if (radarReturn.Source != link.Source)
                        continue;

                    bool isNewer = !latest.HasValue || radarReturn.Timestamp > latest.Value.Timestamp;
                    if (isNewer)
                        latest = radarReturn;
                }

                if (latest.HasValue)
                    link.DataLink.Receive(this, latest.Value);
            }
        }

        internal bool TrySelectReturn(RadarReturn radarReturn)
        {
            bool canSelect = isActiveAndEnabled && Mode == RadarMode.Ltws;
            if (!canSelect || !IsReturnValid(radarReturn))
                return false;

            SelectedReturn = radarReturn;
            return true;
        }

        internal void ClearSelection() => SelectedReturn = null;

        internal bool TryGetSelectedReturn(out RadarReturn radarReturn)
        {
            radarReturn = default;
            if (!isActiveAndEnabled || !SelectedReturn.HasValue)
                return false;

            if (!IsReturnValid(SelectedReturn.Value))
            {
                ClearSelection();
                return false;
            }

            radarReturn = GetLatestReturn(SelectedReturn.Value);
            return true;
        }

        internal bool TryGetLaunchReturn(out RadarReturn radarReturn)
        {
            if (Mode != RadarMode.Stt)
                return TryGetSelectedReturn(out radarReturn);

            radarReturn = default;
            bool hasActiveTrack = isActiveAndEnabled && AcquiredReturn.HasValue;
            if (!hasActiveTrack || !IsReturnValid(AcquiredReturn.Value))
                return false;

            radarReturn = GetLatestReturn(AcquiredReturn.Value);
            return true;
        }

        private RadarReturn GetLatestReturn(RadarReturn radarReturn)
        {
            foreach (RadarReturn current in receiver.Returns)
            {
                bool isNewerTargetReturn = current.Source == radarReturn.Source && current.Timestamp > radarReturn.Timestamp;
                if (isNewerTargetReturn && IsReturnValid(current))
                    radarReturn = current;
            }

            return radarReturn;
        }

        private bool IsReturnValid(RadarReturn radarReturn)
        {
            bool matchesIff = radarReturn.Source != null && radarReturn.Source.MatchesIff(iffToScanFor);
            if (!matchesIff)
                return false;

            bool isFresh = Time.timeAsDouble - radarReturn.Timestamp <= ReturnLifetime;
            return isFresh;
        }

        internal bool TryAcquire(RadarReturn radarReturn)
        {
            bool canScan = Mode == RadarMode.Ltws && isActiveAndEnabled;
            if (!canScan || gimbalSpeed <= 0f)
                return false;

            if (!IsReturnValid(radarReturn))
                return false;

            Vector2 angles = GetAnglesToPosition(radarReturn.Position);
            if (!IsWithinGimbalLimits(angles))
                return false;

            ResetLockState();
            _acquisitionReturn = radarReturn;
            _acquisitionTimeLimit = acquisitionDuration + Vector2.Distance(_gimbalAngles, angles) / gimbalSpeed;
            Mode = RadarMode.Acquiring;
            return true;
        }

        internal void BreakLock()
        {
            Mode = RadarMode.Ltws;
            ResetLockState();
        }

        private void ResetLockState()
        {
            if (transmitter.State != RadarEmissionState.Off)
                transmitter.State = RadarEmissionState.Search;
            
            AcquiredReturn = null;
            _acquisitionReturn = default;
            _acquisitionAligned = false;
            _acquisitionElapsed = 0f;
            _acquisitionTimeLimit = 0f;
            _trackVelocity = Vector3.zero;
            _trackElapsed = 0f;
            TrackingMode = RadarTrackMode.PulseDoppler;
            ResetScan();
        }

        private void UpdateAcquisition()
        {
            _acquisitionElapsed += Time.fixedDeltaTime;
            const float acquisitionRangeGate = 1000f;
            RadarReturn? radarReturn = GetBestReturn(_acquisitionReturn.Position,
                                                     acquisitionAngle,
                                                     acquisitionRangeGate,
                                                     receiver.Returns,
                                                     _acquisitionReturn.RadialVelocity);
            if (radarReturn.HasValue)
            {
                AcquiredReturn = radarReturn;
                _trackVelocity = radarReturn.Value.Source.Velocity;
                _trackElapsed = 0f;
                Mode = RadarMode.Stt;
                transmitter.State = RadarEmissionState.Illuminate;
            }
            else if (_acquisitionElapsed >= _acquisitionTimeLimit)
                BreakLock();
        }

        private void UpdateTracking()
        {
            RadarReflectionSource trackedSource = AcquiredReturn.Value.Source;
            Vector3 predictedPosition = PredictedTrackPosition;
            RadarReturn? radarReturn = null;
            if (TrackingMode == RadarTrackMode.Pulse)
                radarReturn = GetBestReturn(predictedPosition,
                                            trackingAngle,
                                            trackingRangeGate,
                                            receiver.PulseReturns);

            Vector3 recoveryPosition = radarReturn?.Position ?? predictedPosition;
            float radialVelocity = radarReturn?.RadialVelocity ?? AcquiredReturn.Value.RadialVelocity;
            RadarReturn? dopplerReturn = GetBestReturn(recoveryPosition,
                                                       trackingAngle,
                                                       trackingRangeGate,
                                                       receiver.Returns,
                                                       radialVelocity);
            if (dopplerReturn.HasValue)
            {
                radarReturn = dopplerReturn;
                TrackingMode = RadarTrackMode.PulseDoppler;
            }
            else
            {
                radarReturn ??= GetBestReturn(predictedPosition,
                                              trackingAngle,
                                              trackingRangeGate,
                                              receiver.PulseReturns);
                TrackingMode = RadarTrackMode.Pulse;
            }
            if (radarReturn.HasValue)
            {
                _trackVelocity = radarReturn.Value.Source == trackedSource ? (radarReturn.Value.Position - AcquiredReturn.Value.Position) / _trackElapsed : radarReturn.Value.Source.Velocity;
                AcquiredReturn = radarReturn;
                _trackElapsed = 0f;
            }
            else if (_trackElapsed >= trackMemoryTime)
                BreakLock();
        }

        private RadarReturn? GetBestReturn(Vector3 position,
                                           float angle,
                                           float rangeGate,
                                           IReadOnlyList<RadarReturn> returns,
                                           float? previousRadialVelocity = null)
        {
            float bestVelocityDifference = float.PositiveInfinity;
            double bestPower = double.NegativeInfinity;
            RadarReturn? bestReturn = null;
            foreach (RadarReturn radarReturn in returns)
            {
                float velocityDifference = previousRadialVelocity.HasValue ? Mathf.Abs(radarReturn.RadialVelocity - previousRadialVelocity.Value) : 0f;
                bool outsideVelocityGate = previousRadialVelocity.HasValue && velocityDifference > receiver.RadialVelocityGate;
                if (outsideVelocityGate || velocityDifference > bestVelocityDifference)
                    continue;

                bool hasWeakerTiedReturn = velocityDifference == bestVelocityDifference && radarReturn.ReceivedPower <= bestPower;
                if (hasWeakerTiedReturn)
                    continue;

                bool withinTrackGate = IsWithinTrackGate(radarReturn,
                                                         position,
                                                         angle,
                                                         rangeGate);
                if (!withinTrackGate)
                    continue;

                bestVelocityDifference = velocityDifference;
                bestPower = radarReturn.ReceivedPower;
                bestReturn = radarReturn;
            }

            return bestReturn;
        }

        private bool IsWithinTrackGate(RadarReturn radarReturn,
                                       Vector3 position,
                                       float fullAngle,
                                       float rangeGate)
        {
            Vector3 toPosition = position - _transform.position;
            bool withinAngleGate = Vector3.Angle(toPosition, radarReturn.Direction) <= fullAngle * 0.5f;
            if (!withinAngleGate)
                return false;

            bool withinRangeGate = Mathf.Abs(radarReturn.Range - toPosition.magnitude) <= rangeGate;
            return withinRangeGate && IsWithinGimbalLimits(GetAnglesToPosition(radarReturn.Position));
        }

        internal void ChangeDisplayRange(int delta) => displayRangeIndex = Mathf.Clamp(displayRangeIndex + delta,
                                                                                       0,
                                                                                       displayRanges.Length - 1);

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
            receiver.ClearReturns();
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

        private bool IsWithinGimbalLimits(Vector2 angles)
        {
            bool withinAzimuth = Mathf.Abs(angles.x) <= foR * 0.5f, withinElevation = angles.y >= minimumElevation && angles.y <= maximumElevation;
            return withinAzimuth && withinElevation;
        }

        private Vector2 ClampGimbalAngles(Vector2 angles) => new(Mathf.Clamp(angles.x,
                                                                             -foR * 0.5f,
                                                                             foR * 0.5f), Mathf.Clamp(angles.y,
                                                                                                      minimumElevation,
                                                                                                      maximumElevation));
    }
}