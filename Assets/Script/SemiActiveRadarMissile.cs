using UnityEngine;

namespace WarThunderClone
{
    internal class SemiActiveRadarMissile : RadarMissile
    {
        //s
        [Header("Track Loss"), Min(0f), SerializeField] private float acquisitionTime = 3f;
        private RadarReturn? _launchReturn;
        private AircraftRadar _launchRadar;
        private float _acquisitionDeadline;
        private bool HasMidcourseMemory => DataLink != null &&
                                           DataLink.HasTargetMemory &&
                                           (!HasAcquiredTrack || LastSeekerReturn?.Source == DataLink.Source);
        protected Vector3 PredictedTargetPosition => HasMidcourseMemory ? DataLink.PredictedTargetPosition : HasAcquiredTrack ? PredictedSeekerPosition : _launchReturn.Value.Position;
        private bool GuidanceLost { get; set; }
        internal bool NeedsIllumination => isActiveAndEnabled && Launched && !GuidanceLost;

        protected override bool CanReceive
        {
            get
            {
                bool hasIllumination = Launched &&
                                       base.CanReceive &&
                                       Transmitter.IsIlluminating;
                if (!hasIllumination || _launchRadar == null)
                    return false;
                
                return _launchRadar.Mode == RadarMode.Stt && _launchRadar.AcquiredReturn.HasValue;
            }
        }
        internal override RadarReflectionSource IlluminationTarget => NeedsIllumination ? (LastSeekerReturn ?? _launchReturn)?.Source : null;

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
                bool acquisitionExpired = !HasAcquiredTrack && Time.time > _acquisitionDeadline,
                     lostAcquiredTrack = HasAcquiredTrack && !HasRadarSource,
                     trackMemoryExpired = lostAcquiredTrack && !HasTrackMemory;
                if (acquisitionExpired || trackMemoryExpired)
                {
                    ExpireTrack();
                    return;
                }
            }

            if (_launchReturn.HasValue)
                TrySetSeekerCue(PredictedTargetPosition);

            base.UpdateSensor();

            if (HasRadarSource)
            {
                if (DataLink != null)
                    DataLink.TryUpdateTargetReturn(TrackedReturn.Value);
            }
            else
            {
                bool launchedWithTrack = Launched && HasAcquiredTrack, guidanceMemoryExpired = launchedWithTrack &&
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

            if (HasMidcourseMemory)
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

            base.UpdateGuidance();
        }

        private void ExpireTrack()
        {
            GuidanceLost = true;
            if (DataLink != null)
                DataLink.Close();
            
            base.LoseTrack();
        }

        internal override void ReplaceTarget(RadarReflectionSource previous, RadarReflectionSource replacement)
        {
            base.ReplaceTarget(previous, replacement);
            _launchReturn = _launchReturn?.WithReplacedSource(previous, replacement);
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

            _launchReturn = launchReturn;
            _launchRadar = radar;
            GuidanceLost = false;
            if (DataLink != null)
                DataLink.Initialize(this,
                                    radar,
                                    launchReturn);
            return true;
        }
    }
}