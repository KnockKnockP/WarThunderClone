using UnityEngine;

namespace WarThunderClone
{
    internal abstract class SemiActiveRadarMissile : RadarMissile
    {
        //s
        [Header("Track Loss"), Min(0f), SerializeField] private float trackMemoryTime = 0.75f, acquisitionTime = 3f;
        private RadarReturn? _lastReturn;
        private AircraftRadar _launchRadar;
        private Vector3 _targetVelocity;
        private float _acquisitionDeadline;
        private bool _hasAcquiredTrack;
        private double TrackAge => System.Math.Max(0d, Time.timeAsDouble - _lastReturn.Value.Timestamp);
        private Vector3 PredictedTargetPosition => _lastReturn.Value.Position + _targetVelocity * (float)System.Math.Min(TrackAge, trackMemoryTime);
        private bool GuidanceLost { get; set; }
        private bool HasTrackMemory => !GuidanceLost && _hasAcquiredTrack && TrackAge <= trackMemoryTime;

        protected override bool CanReceive => base.CanReceive &&
                                              Transmitter.IsIlluminating &&
                                              _launchRadar.AcquiredReturn?.Source == _lastReturn?.Source;
        internal override RadarSeekerMode SeekerMode => RadarSeekerMode.SemiActive;
        internal override RadarReflectionSource IlluminationTarget => isActiveAndEnabled &&
                                                                      Launched &&
                                                                      !GuidanceLost ? _lastReturn?.Source : null;

        private void OnDisable() => ClearSeekerTrack();

        protected override void OnLaunched()
        {
            _acquisitionDeadline = Time.time + acquisitionTime;
            _launchRadar?.AddSemiActiveMissile(this);
        }

        protected override void UpdateSensor()
        {
            if (GuidanceLost)
                return;

            if (Launched &&
                ((!_hasAcquiredTrack && Time.time > _acquisitionDeadline) ||
                 (_hasAcquiredTrack && !HasRadarSource && !HasTrackMemory)))
            {
                ExpireTrack();
                return;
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
            }
            else if (Launched && _hasAcquiredTrack && !HasTrackMemory)
                ExpireTrack();
        }

        protected override void UpdateGuidance()
        {
            if (HasRadarSource)
            {
                base.UpdateGuidance();
                return;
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
            base.LoseTrack();
        }

        internal override bool TryPrepareLaunch(AircraftRadar radar)
        {
            if (!radar.isActiveAndEnabled ||
                radar.Mode != RadarMode.Stt ||
                !radar.AcquiredReturn.HasValue ||
                !radar.Transmitter.IsIlluminating)
                return false;

            RadarReturn launchReturn = radar.AcquiredReturn.Value;
            if (!TrySetLaunchCue(radar.Transmitter, launchReturn))
                return false;

            _lastReturn = launchReturn;
            _launchRadar = radar;
            _targetVelocity = Vector3.zero;
            _hasAcquiredTrack = GuidanceLost = false;
            return true;
        }
    }
}