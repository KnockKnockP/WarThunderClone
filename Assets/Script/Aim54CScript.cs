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
            if (DataLink.TargetReturn.HasValue && Launched)
            {
                bool withinActiveRange = (DataLink.PredictedTargetPosition - transform.position).sqrMagnitude <= activeRange * activeRange, shouldActivateSeeker = !DataLink.HasTargetMemory || withinActiveRange;
                if (shouldActivateSeeker)
                    SeekerActive = true;
            }

            UpdateEmissionState();

            if (DataLink.TargetReturn.HasValue)
                TrySetSeekerCue(DataLink.PredictedTargetPosition);

            base.UpdateSensor();

            if (HasRadarSource)
                DataLink.TryUpdateTargetReturn(TrackedReturn.Value);

            UpdateEmissionState();

            if (HasRadarSource && !Terminal)
            {
                Terminal = true;
                DataLink.Close();
            }
        }

        protected override void UpdateGuidance()
        {
            if (HasRadarSource)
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

        protected override bool CanTrackReturn(RadarReturn radarReturn) => radarReturn.Source == DataLink.Source;

        protected override void LoseTrack() => ClearSeekerTrack();

        private void UpdateEmissionState()
        {
            bool shouldEmit = Launched && SeekerActive;
            if (!shouldEmit)
            {
                activeTransmitter.State = RadarEmissionState.Off;
                return;
            }

            activeTransmitter.State = HasRadarSource ? RadarEmissionState.Track : RadarEmissionState.Search;
        }

        internal override bool TryPrepareLaunch(AircraftRadar radar)
        {
            bool seekerReady = activeTransmitter.isActiveAndEnabled && radar.Transmitter.IsEmitting;
            if (!seekerReady || !radar.TryGetLaunchReturn(out RadarReturn launchReturn))
                return false;

            bool hasLaunchCue = TrySetLaunchCue(radar.Transmitter, launchReturn);
            if (!hasLaunchCue)
                return false;

            DataLink.Initialize(this,
                                radar,
                                launchReturn);
            SeekerActive = Terminal = false;
            return true;
        }
    }
}