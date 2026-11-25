using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Aim54CScript : RadarMissile
    {
        [Header("ARH"), SerializeField] private RadarTransmitter activeTransmitter = null;
        //m
        [Min(0f), SerializeField] private float activeRange = 18520f;
        private bool SeekerActive { get; set; }
        private bool Terminal { get; set; }
        //s
        [Header("Recovery"), Min(0f), SerializeField] private float acquisitionTime = 3f;
        private float _acquisitionDeadline;
        private bool _guidanceLost;
        protected override RadarTransmitter SeekerTransmitter => activeTransmitter;
        protected override bool OwnsSeekerTransmitter => true;
        protected override bool CanReceive => Launched && SeekerActive && base.CanReceive;

        //m
        [Header("Loft"), Min(0f), SerializeField] private float loftHeight = 18288f, fullLoftRange = 55560f;
        private Vector3 MidcourseAimPosition
        {
            get
            {
                Vector3 position = DataLink.PredictedTargetPosition;
                if (SeekerActive)
                    return position;

                float blend = Mathf.InverseLerp(activeRange,
                                                fullLoftRange,
                                                Vector3.Distance(position, transform.position));
                position.y += Mathf.SmoothStep(0f,
                                               loftHeight,
                                               blend);
                return position;
            }
        }

        internal override float TimeToPitbull
        {
            get
            {
                if (SeekerActive)
                    return 0f;

                if (!DataLink.TargetReturn.HasValue)
                    return float.PositiveInfinity;

                Vector3 offset = DataLink.PredictedTargetPosition - transform.position;
                float range = offset.magnitude;
                if (range <= activeRange)
                    return 0f;

                float closingSpeed = Vector3.Dot(aeroBody.Velocity - DataLink.TargetVelocity, offset / range), timeToRange = closingSpeed > 0f ? (range - activeRange) / closingSpeed : float.PositiveInfinity;
                return Mathf.Min(timeToRange, DataLink.TargetMemoryRemaining);
            }
        }

        private void OnDisable()
        {
            activeTransmitter.State = RadarEmissionState.Off;
            DataLink.Close();
            ClearSeekerTrack();
        }

        protected override void OnLaunched() => DataLink.Open();

        protected override void UpdateSensor()
        {
            if (_guidanceLost)
                return;

            if (DataLink.TargetReturn.HasValue && Launched)
            {
                bool withinActiveRange = (DataLink.PredictedTargetPosition - transform.position).sqrMagnitude <= activeRange * activeRange, shouldActivateSeeker = !DataLink.HasTargetMemory || withinActiveRange;
                if (shouldActivateSeeker && !SeekerActive)
                {
                    SeekerActive = true;
                    _acquisitionDeadline = Time.time + acquisitionTime;
                }
            }

            bool acquisitionExpired = SeekerActive && !HasAcquiredTrack && !DataLink.HasTargetMemory && Time.time > _acquisitionDeadline,
                 trackExpired = HasAcquiredTrack && !HasTrackMemory;
            if (acquisitionExpired || trackExpired)
            {
                _guidanceLost = true;
                DataLink.Close();
                LoseTrack();
                UpdateEmissionState();
                return;
            }

            UpdateEmissionState();

            if (HasAcquiredTrack)
                TrySetSeekerCue(PredictedSeekerPosition);
            else if (DataLink.TargetReturn.HasValue)
                TrySetSeekerCue(DataLink.PredictedTargetPosition);

            base.UpdateSensor();

            UpdateEmissionState();

            if (HasRadarSource && !Terminal)
            {
                Terminal = true;
                DataLink.Close();
            }
        }

        protected override void UpdateGuidance()
        {
            if (_guidanceLost)
                return;

            if (HasRadarSource || HasAcquiredTrack)
            {
                base.UpdateGuidance();
                return;
            }

            if (DataLink.TryGetGuidanceAcceleration(transform.position,
                                                    aeroBody.Velocity,
                                                    pnValue,
                                                    out Vector3 acceleration,
                                                    MidcourseAimPosition))
                SetGuidanceAcceleration(acceleration);
        }

        private void UpdateEmissionState()
        {
            bool shouldEmit = Launched && SeekerActive && !_guidanceLost;
            if (!shouldEmit)
            {
                activeTransmitter.State = RadarEmissionState.Off;
                return;
            }

            activeTransmitter.State = HasRadarSource ? RadarEmissionState.Track : RadarEmissionState.Search;
        }

        internal override bool TryPrepareLaunch(IRadarFireControl radar)
        {
            IMissileDataLinkSource dataLinkSource = radar as IMissileDataLinkSource;
            bool seekerReady = radar is { IsActive: true } &&
                               dataLinkSource != null &&
                               activeTransmitter.isActiveAndEnabled &&
                               radar.Transmitter != null &&
                               radar.Transmitter.IsEmitting;
            if (!seekerReady || !radar.TryGetLaunchReturn(out RadarReturn launchReturn))
                return false;

            bool hasLaunchCue = TrySetLaunchCue(radar.Transmitter, launchReturn);
            if (!hasLaunchCue)
                return false;

            DataLink.Initialize(this,
                                dataLinkSource,
                                launchReturn);
            SeekerActive = Terminal = false;
            _guidanceLost = false;
            return true;
        }
    }
}