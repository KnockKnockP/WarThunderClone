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

        protected override RadarTransmitter SeekerTransmitter => activeTransmitter;
        protected override bool CanReceive => Launched && SeekerActive && base.CanReceive;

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
            activeTransmitter.Transmitting = activeTransmitter.Illuminating = false;
            base.OnDisable();
        }

        protected override void UpdateSensor()
        {
            if (TargetReturn.HasValue &&
                Launched &&
                (!HasTargetMemory || (PredictedTargetPosition - transform.position).sqrMagnitude <= activeRange * activeRange))
                SeekerActive = true;

            activeTransmitter.Transmitting = Launched && SeekerActive;
            activeTransmitter.Illuminating = false;

            base.UpdateSensor();

            if (HasRadarSource && !Terminal)
            {
                Terminal = true;
                EndDataLink();
            }
        }

        internal override bool TryPrepareLaunch(AircraftRadar radar)
        {
            if (!activeTransmitter.isActiveAndEnabled || !base.TryPrepareLaunch(radar))
                return false;

            SeekerActive = Terminal = false;
            return true;
        }
    }
}