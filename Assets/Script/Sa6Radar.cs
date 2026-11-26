using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Sa6Radar : MonoBehaviour, IRadarFireControl
    {
        //m
        private const float LockRange = 42000f,
                            ShootRange = 17300f,
                            MinimumShootRange = 3500f,
                            MinimumEngagementAltitude = 60f,
                            MaximumEngagementAltitude = 7000f,
        //m/s
                            MinimumTargetSpeed = 60f,
                            MaximumTargetSpeed = 600f,
        //degrees/s
                            SearchRotationSpeed = 90f,
                            TrackingAzimuthSpeed = 20f,
                            TrackingElevationSpeed = 10f,
        //degrees
                            MinimumElevation = -4f,
                            MaximumElevation = 45f,
        //s
                            AcquisitionTime = 22f,
                            AcquisitionTimeout = 8f,
                            TrackMemoryTime = 1f, 
                            LaunchInterval = 5f;

        [Header("Search Radar"), SerializeField] private Transform searchAzimuth = null;
        [SerializeField] private Transform searchElevation = null;
        [SerializeField] private RadarTransmitter searchTransmitter = null;
        [SerializeField] private RadarReceiver searchReceiver = null;
        internal Transform SearchAzimuth => searchAzimuth;
        internal Transform SearchElevation => searchElevation;
        internal RadarTransmitter SearchTransmitter => searchTransmitter;
        internal RadarReceiver SearchReceiver => searchReceiver;

        [Header("Tracking Radar"), SerializeField] private Transform trackingAzimuth = null;
        [SerializeField] private Transform trackingElevation = null;
        [SerializeField] private RadarTransmitter trackingTransmitter = null;
        [SerializeField] private RadarReceiver trackingReceiver = null;
        internal Transform TrackingAzimuth => trackingAzimuth;
        internal Transform TrackingElevation => trackingElevation;
        internal RadarTransmitter TrackingTransmitter => trackingTransmitter;
        internal RadarReceiver TrackingReceiver => trackingReceiver;

        [Header("IFF"), SerializeField] private Iff iffToScanFor = Iff.Blufor;
        private RadarReturn? _targetReturn;
        private Vector3 _targetVelocity;
        private float _acquisitionElapsed;
        private bool _hasTrackingReturn;
        private Vector3 PredictedTargetPosition => _targetReturn.Value.PredictPosition(_targetVelocity,
                                                                                     (float)(Time.fixedTimeAsDouble - _targetReturn.Value.Timestamp),
                                                                                     TrackMemoryTime);
        internal bool IsTracking { get; private set; }
        internal RadarReturn? TrackedReturn => isActiveAndEnabled && IsTracking ? _targetReturn : null;
        internal bool CanShoot => TrackedReturn.HasValue &&
                                  _hasTrackingReturn &&
                                  IsWithinShootRange(_targetReturn.Value.Range) &&
                                  _targetReturn.Value.Position.y - transform.position.y is >= MinimumEngagementAltitude and <= MaximumEngagementAltitude &&
                                  _targetVelocity.sqrMagnitude is >= MinimumTargetSpeed * MinimumTargetSpeed and <= MaximumTargetSpeed * MaximumTargetSpeed &&
                                  Time.fixedTime >= _nextLaunchTime &&
                                  (_supportedMissile == null || !_supportedMissile.NeedsIllumination);
        private SemiActiveRadarMissile _supportedMissile;
        private float _nextLaunchTime;

        internal readonly List<Sa6Launcher> Launchers = new();

        internal static bool IsWithinShootRange(float range) => range is >= MinimumShootRange and <= ShootRange;

        bool IRadarFireControl.IsActive => this != null && isActiveAndEnabled;
        RadarTransmitter IRadarFireControl.Transmitter => trackingTransmitter;
        RadarReturn? IRadarFireControl.TrackedReturn => this != null ? TrackedReturn : null;

        bool IRadarFireControl.TryGetLaunchReturn(out RadarReturn radarReturn)
        {
            radarReturn = TrackedReturn.GetValueOrDefault();
            return CanShoot;
        }

        void IRadarFireControl.AddSemiActiveMissile(SemiActiveRadarMissile missile)
        {
            _supportedMissile = missile;
            _nextLaunchTime = Time.fixedTime + LaunchInterval;
        }

        private void OnEnable()
        {
            searchTransmitter.State = RadarEmissionState.Search;
            DropTrack();

            foreach (Sa6Launcher launcher in Launchers.Where(launcher => launcher != null))
                launcher.Radar = this;
        }

        private void FixedUpdate()
        {
            searchAzimuth.Rotate(Vector3.up, SearchRotationSpeed * Time.fixedDeltaTime);
            searchReceiver.Simulate(searchTransmitter, iffToScanFor);
            searchTransmitter.SimulateIllumination(transform);

            if (!_targetReturn.HasValue)
                AcquireTarget();

            if (_targetReturn.HasValue)
                UpdateTracking();

            trackingTransmitter.ContinuousWave = IsTracking;
            trackingTransmitter.SimulateIllumination(transform);
            TryFire();
        }

        private void OnDisable()
        {
            searchTransmitter.State = RadarEmissionState.Off;
            searchReceiver.ClearReturns();
            DropTrack();
            
            foreach (Sa6Launcher launcher in Launchers.Where(launcher => launcher != null && launcher.Radar == this))
                launcher.Radar = null;
        }

        private void AcquireTarget()
        {
            foreach (RadarReturn radarReturn in searchReceiver.Returns)
                if (radarReturn.Range <= LockRange && (!_targetReturn.HasValue || radarReturn.Range < _targetReturn.Value.Range))
                {
                    _targetReturn = radarReturn;
                    _targetVelocity = radarReturn.Source.Velocity;
                }
        }

        private void UpdateTracking()
        {
            RadarReflectionSource source = _targetReturn.Value.Source;
            Vector3 position = PredictedTargetPosition;
            bool validTarget = source != null &&
                               source.isActiveAndEnabled &&
                               source.MatchesIff(iffToScanFor) &&
                               (position - trackingTransmitter.Position).sqrMagnitude <= LockRange * LockRange;
            if (!validTarget || !AimTracking(position))
            {
                DropTrack();
                return;
            }

            trackingTransmitter.State = RadarEmissionState.Track;
            trackingReceiver.Simulate(trackingTransmitter, iffToScanFor);
            _hasTrackingReturn = false;
            foreach (RadarReturn radarReturn in trackingReceiver.Returns)
            {
                if (radarReturn.Source != source)
                    continue;

                double elapsed = radarReturn.Timestamp - _targetReturn.Value.Timestamp;
                if (elapsed > 0d)
                    _targetVelocity = (radarReturn.Position - _targetReturn.Value.Position) / (float)elapsed;

                _targetReturn = radarReturn;
                _hasTrackingReturn = true;
                break;
            }

            if (_hasTrackingReturn)
            {
                _acquisitionElapsed += Time.fixedDeltaTime;
                IsTracking = IsTracking || _acquisitionElapsed >= AcquisitionTime;
            }
            else
            {
                _acquisitionElapsed = 0f;
                float timeout = IsTracking ? TrackMemoryTime : AcquisitionTimeout;
                if (Time.fixedTimeAsDouble - _targetReturn.Value.Timestamp > timeout)
                {
                    DropTrack();
                    return;
                }
            }

            if (IsTracking && _hasTrackingReturn)
                trackingTransmitter.State = RadarEmissionState.Illuminate;
        }

        private bool AimTracking(Vector3 position)
        {
            Vector3 direction = trackingAzimuth.parent.InverseTransformDirection(position - trackingTransmitter.Position);
            Vector2 angles = RadarMath.GetGimbalAngles(direction);
            if (angles.y is < MinimumElevation or > MaximumElevation)
                return false;

            trackingAzimuth.localRotation = Quaternion.RotateTowards(trackingAzimuth.localRotation,
                                                                     Quaternion.Euler(0f,
                                                                                      angles.x,
                                                                                      0f),
                                                                     TrackingAzimuthSpeed * Time.fixedDeltaTime);
            trackingElevation.localRotation = Quaternion.RotateTowards(trackingElevation.localRotation,
                                                                       Quaternion.Euler(-angles.y,
                                                                                        0f,
                                                                                        0f),
                                                                       TrackingElevationSpeed * Time.fixedDeltaTime);
            return true;
        }

        private void TryFire()
        {
            if (!CanShoot)
                return;
            
            _ = Launchers.Any(launcher => launcher != null &&
                                          launcher.Radar == this &&
                                          launcher.TryFire());
        }

        private void DropTrack()
        {
            _targetReturn = null;
            _targetVelocity = Vector3.zero;
            _acquisitionElapsed = 0f;
            _hasTrackingReturn = IsTracking = false;
            trackingTransmitter.State = RadarEmissionState.Off;
            trackingReceiver.ClearReturns();
        }

        internal void ReplaceTarget(RadarReflectionSource previous, RadarReflectionSource replacement)
        {
            _targetReturn = _targetReturn?.WithReplacedSource(previous, replacement);
            searchReceiver.ReplaceTarget(previous, replacement);
            trackingReceiver.ReplaceTarget(previous, replacement);
        }
    }
}