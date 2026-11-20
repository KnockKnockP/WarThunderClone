using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Aim54CScript : DataLinkRadarMissile
    {
        [Header("ARH"), SerializeField] private RadarTransmitter activeTransmitter = null;
        //m
        [Min(0f), SerializeField] private float activeRange = 18520f;
        private bool SeekerActive { get; set; }
        private bool Terminal { get; set; }

        //m
        [Header("Loft"), Min(0f), SerializeField] private float loftHeight = 18288f, fullLoftRange = 55560f;

        protected override RadarTransmitter SeekerTransmitter => activeTransmitter;
        protected override bool OwnsSeekerTransmitter => true;
        protected override bool CanReceive => Launched && SeekerActive && base.CanReceive;

        protected override Vector3 MidcourseAimPosition
        {
            get
            {
                Vector3 position = PredictedTargetPosition;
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

        internal override RadarSeekerMode SeekerMode => RadarSeekerMode.Active;

        internal override float TimeToPitbull
        {
            get
            {
                if (SeekerActive)
                    return 0f;

                Vector3 offset = PredictedTargetPosition - transform.position;
                float range = offset.magnitude;
                if (range <= activeRange)
                    return 0f;

                float closingSpeed = Vector3.Dot(aeroBody.Velocity - TargetVelocity, offset / range), timeToRange = closingSpeed > 0f ? (range - activeRange) / closingSpeed : float.PositiveInfinity;
                return Mathf.Min(timeToRange, TargetMemoryRemaining);
            }
        }

        protected override void OnDisable()
        {
            activeTransmitter.State = RadarEmissionState.Off;
            base.OnDisable();
        }

        protected override void UpdateSensor()
        {
            if (TargetReturn.HasValue &&
                Launched &&
                (!HasTargetMemory || (PredictedTargetPosition - transform.position).sqrMagnitude <= activeRange * activeRange))
                SeekerActive = true;

            UpdateEmissionState();

            base.UpdateSensor();
            UpdateEmissionState();

            if (HasRadarSource && !Terminal)
            {
                Terminal = true;
                EndDataLink();
            }
        }

        private void UpdateEmissionState() => activeTransmitter.State = Launched && SeekerActive ? HasRadarSource ? RadarEmissionState.Track : RadarEmissionState.Search : RadarEmissionState.Off;

        internal override bool TryPrepareLaunch(AircraftRadar radar)
        {
            if (!activeTransmitter.isActiveAndEnabled || !base.TryPrepareLaunch(radar))
                return false;

            SeekerActive = Terminal = false;
            return true;
        }
    }
}