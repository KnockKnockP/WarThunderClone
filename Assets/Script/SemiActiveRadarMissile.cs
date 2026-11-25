using UnityEngine;

namespace WarThunderClone
{
    internal class SemiActiveRadarMissile : RadarMissile
    {
        private RadarReturn? _launchReturn;
        private IRadarFireControl _launchRadar;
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
                if (!hasIllumination || _launchRadar is not { IsActive: true })
                    return false;
                
                return _launchRadar.TrackedReturn.HasValue;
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
            const float acquisitionTime = 3f;
            _acquisitionDeadline = Time.time + acquisitionTime;
            if (_launchRadar is not { IsActive: true })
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

        internal override bool TryPrepareLaunch(IRadarFireControl radar)
        {
            bool radarReady = radar is { IsActive: true };
            if (!radarReady)
                return false;

            RadarReturn? trackedReturn = radar.TrackedReturn;
            bool hasIlluminatedTrack = trackedReturn.HasValue &&
                                       radar.Transmitter != null &&
                                       radar.Transmitter.IsIlluminating;
            if (!hasIlluminatedTrack)
                return false;

            IMissileDataLinkSource dataLinkSource = radar as IMissileDataLinkSource;
            if (DataLink != null && dataLinkSource == null)
                return false;

            RadarReturn launchReturn = trackedReturn.Value;
            if (!TrySetLaunchCue(radar.Transmitter, launchReturn))
                return false;

            _launchReturn = launchReturn;
            _launchRadar = radar;
            GuidanceLost = false;
            if (DataLink != null)
                DataLink.Initialize(this,
                                    dataLinkSource,
                                    launchReturn);
            return true;
        }
    }
}