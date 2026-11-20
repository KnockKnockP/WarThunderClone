using UnityEngine;

namespace WarThunderClone
{
    internal class SemiActiveRadarMissile : RadarMissile
    {
        //s
        [Header("Track Loss"), Min(0f), SerializeField] private float trackMemoryTime = 0.75f, acquisitionTime = 3f;
        private RadarReturn? _lastReturn;
        private AircraftRadar _launchRadar;
        private Vector3 _targetVelocity;
        private float _acquisitionDeadline;
        private bool _hasAcquiredTrack;
        private double TrackAge => System.Math.Max(0d, Time.timeAsDouble - _lastReturn.Value.Timestamp);
        private bool HasMidcourseMemory => DataLink != null && DataLink.HasTargetMemory;
        private Vector3 PredictedTargetPosition => HasMidcourseMemory ? DataLink.PredictedTargetPosition : _lastReturn.Value.Position + _targetVelocity * (float)System.Math.Min(TrackAge, trackMemoryTime);
        private bool GuidanceLost { get; set; }
        private bool HasTrackMemory => !GuidanceLost && _hasAcquiredTrack && TrackAge <= trackMemoryTime;

        protected override bool CanReceive
        {
            get
            {
                bool hasIllumination = base.CanReceive && Transmitter.IsIlluminating;
                if (!hasIllumination || _launchRadar == null)
                    return false;
                
                return _launchRadar.AcquiredReturn?.Source == _lastReturn?.Source;
            }
        }
        internal override RadarReflectionSource IlluminationTarget
        {
            get
            {
                bool needsIllumination = isActiveAndEnabled &&
                                         Launched &&
                                         !GuidanceLost;
                return needsIllumination ? _lastReturn?.Source : null;
            }
        }

        private void OnDisable()
        {
            if (DataLink != null)
                DataLink.Close();

            ClearSeekerTrack();
        }

        protected override void OnLaunched()
        {
            _acquisitionDeadline = Time.time + acquisitionTime;
            if (_launchRadar == null)
                return;

            _launchRadar.AddSemiActiveMissile(this);
            if (DataLink != null)
                DataLink.Open();
        }

        protected override void UpdateSensor()
        {
            if (GuidanceLost)
                return;

            if (Launched && !HasMidcourseMemory)
            {
                bool acquisitionExpired = !_hasAcquiredTrack && Time.time > _acquisitionDeadline,
                     lostAcquiredTrack = _hasAcquiredTrack && !HasRadarSource,
                     trackMemoryExpired = lostAcquiredTrack && !HasTrackMemory;
                if (acquisitionExpired || trackMemoryExpired)
                {
                    ExpireTrack();
                    return;
                }
            }

            if (_lastReturn.HasValue)
                TrySetSeekerCue(PredictedTargetPosition);

            base.UpdateSensor();

            if (HasRadarSource)
            {
                RadarReturn radarReturn = TrackedReturn.Value;
                double elapsed = radarReturn.Timestamp - _lastReturn.Value.Timestamp;
                if (elapsed > 0d)
                    _targetVelocity = (radarReturn.Position - _lastReturn.Value.Position) / (float)elapsed;

                _lastReturn = radarReturn;
                _hasAcquiredTrack = true;
                if (DataLink != null)
                    DataLink.TryUpdateTargetReturn(radarReturn);
            }
            else
            {
                bool launchedWithTrack = Launched && _hasAcquiredTrack, guidanceMemoryExpired = launchedWithTrack &&
                                                                                                !HasTrackMemory &&
                                                                                                !HasMidcourseMemory;
                if (guidanceMemoryExpired)
                    ExpireTrack();
            }
        }

        protected override void UpdateGuidance()
        {
            if (HasRadarSource)
            {
                base.UpdateGuidance();
                return;
            }

            if (GuidanceLost)
                return;

            if (DataLink != null)
            {
                bool hasMidcourseGuidance = DataLink.TryGetGuidanceAcceleration(transform.position,
                                                                                aeroBody.Velocity,
                                                                                pnValue,
                                                                                out Vector3 acceleration);
                if (hasMidcourseGuidance)
                {
                    SetGuidanceAcceleration(acceleration);
                    return;
                }
            }

            if (!HasTrackMemory)
                return;

            Vector3 offset = PredictedTargetPosition - transform.position;
            if (offset.sqrMagnitude < 1f)
                return;

            Vector3 relativeVelocity = _targetVelocity - aeroBody.Velocity, angularVelocity = Vector3.Cross(offset, relativeVelocity) / offset.sqrMagnitude;
            SetGuidanceAcceleration(Vector3.Cross(angularVelocity, aeroBody.Velocity) * pnValue);
        }

        protected override bool CanTrackReturn(RadarReturn radarReturn) => radarReturn.Source == _lastReturn.Value.Source;

        protected override void LoseTrack() => ClearSeekerTrack();

        private void ExpireTrack()
        {
            GuidanceLost = true;
            if (DataLink != null)
                DataLink.Close();
            
            base.LoseTrack();
        }

        internal override bool TryPrepareLaunch(AircraftRadar radar)
        {
            bool radarReady = radar.isActiveAndEnabled && radar.Mode == RadarMode.Stt;
            if (!radarReady)
                return false;

            bool hasIlluminatedTrack = radar.AcquiredReturn.HasValue && radar.Transmitter.IsIlluminating;
            if (!hasIlluminatedTrack)
                return false;

            RadarReturn launchReturn = radar.AcquiredReturn.Value;
            if (!TrySetLaunchCue(radar.Transmitter, launchReturn))
                return false;

            _lastReturn = launchReturn;
            _launchRadar = radar;
            _targetVelocity = Vector3.zero;
            _hasAcquiredTrack = GuidanceLost = false;
            if (DataLink != null)
                DataLink.Initialize(this,
                                    radar,
                                    launchReturn);
            return true;
        }
    }
}