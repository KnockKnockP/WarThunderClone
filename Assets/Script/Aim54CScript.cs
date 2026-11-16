using System;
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
        
        private int _dataLinkGeneration;
        private double _nextDataLinkTime;
        private AircraftRadar LaunchRadar { get; set; }
        private RadarReturn? LaunchReturn { get; set; }

        //s
        [Header("Midcourse"), Min(0f), SerializeField] private float targetMemoryTime = 20f;
        private double TargetAge => Math.Max(0d, Time.timeAsDouble - TargetReturn.Value.Timestamp);
        private RadarReturn? TargetReturn { get; set; }
        private bool HasTargetMemory => TargetReturn.HasValue && TargetAge <= targetMemoryTime;
        private bool HasTargetVelocity { get; set; }
        //m/s
        private Vector3 TargetVelocity { get; set; }
        //m
        private Vector3 PredictedTargetPosition => TargetReturn.Value.Position + TargetVelocity * (float)Math.Min(TargetAge, targetMemoryTime);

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

                float closingSpeed = Vector3.Dot(aeroBody.Velocity - TargetVelocity, offset / range),
                      timeToRange = closingSpeed > 0f ? (range - activeRange) / closingSpeed : float.PositiveInfinity,
                      memoryRemaining = (float)Math.Max(0d, targetMemoryTime - TargetAge);
                return Mathf.Min(timeToRange, memoryRemaining);
            }
        }

        private void OnDisable()
        {
            activeTransmitter.Transmitting = activeTransmitter.Illuminating = false;
            
            if (LaunchRadar != null)
                LaunchRadar.UnregisterMissile(this);
            
            ClearSeekerTrack();
        }

        protected override void OnLaunched()
        {
            if (LaunchRadar != null)
            {
                _dataLinkGeneration = LaunchRadar.DataLinkGeneration;
                LaunchRadar.RegisterMissile(this, TargetReturn.Value.Source);
            }
        }

        protected override void UpdateSensor()
        {
            if (TargetReturn.HasValue)
            {
                Vector3 position = PredictedTargetPosition;
                TrySetSeekerCue(position);
                if (Launched && (!HasTargetMemory || (position - transform.position).sqrMagnitude <= activeRange * activeRange))
                    SeekerActive = true;
            }

            activeTransmitter.Transmitting = Launched && SeekerActive;
            activeTransmitter.Illuminating = false;

            base.UpdateSensor();

            if (!HasRadarSource)
                return;

            TryUpdateTargetReturn(TrackedReturn.Value);
            if (!Terminal)
            {
                Terminal = true;
                
                if (LaunchRadar != null)
                    LaunchRadar.UnregisterMissile(this);
            }
        }

        protected override void UpdateGuidance()
        {
            if (HasRadarSource)
            {
                base.UpdateGuidance();
                return;
            }

            if (!HasTargetMemory)
                return;

            Vector3 offset = PredictedTargetPosition - transform.position;
            if (offset.sqrMagnitude < 1f)
                return;

            Vector3 relativeVelocity = TargetVelocity - aeroBody.Velocity, angularVelocity = Vector3.Cross(offset, relativeVelocity) / offset.sqrMagnitude;
            SetGuidanceAcceleration(Vector3.Cross(angularVelocity, aeroBody.Velocity) * pnValue);
        }

        protected override bool CanTrackReturn(RadarReturn radarReturn) => radarReturn.Source == TargetReturn.Value.Source;

        protected override void LoseTrack() => ClearSeekerTrack();

        internal override bool CanReceiveDataLink(AircraftRadar radar) => isActiveAndEnabled &&
                                                                          Launched &&
                                                                          !Terminal &&
                                                                          LaunchRadar == radar &&
                                                                          _dataLinkGeneration == radar.DataLinkGeneration &&
                                                                          TargetReturn.HasValue;

        internal override bool TryReceiveDataLink(AircraftRadar radar, RadarReturn radarReturn)
        {
            if (!CanReceiveDataLink(radar) || Time.timeAsDouble < _nextDataLinkTime)
                return false;

            double age = Time.timeAsDouble - radarReturn.Timestamp;
            if (!(age >= 0d && age <= radar.ReturnLifetime) ||
                !radar.CanSendDataLink(this) ||
                !TryUpdateTargetReturn(radarReturn))
                return false;

            _nextDataLinkTime = Time.timeAsDouble + radar.DataLinkInterval;
            return true;
        }

        private bool TryUpdateTargetReturn(RadarReturn radarReturn)
        {
            if (radarReturn.Source != TargetReturn.Value.Source ||
                !(radarReturn.Timestamp > TargetReturn.Value.Timestamp))
                return false;

            double elapsed = radarReturn.Timestamp - TargetReturn.Value.Timestamp;
            HasTargetVelocity = elapsed <= targetMemoryTime;
            TargetVelocity = HasTargetVelocity ? (radarReturn.Position - TargetReturn.Value.Position) / (float)elapsed : Vector3.zero;
            TargetReturn = radarReturn;
            return true;
        }

        internal override bool TryPrepareLaunch(AircraftRadar radar)
        {
            if (!activeTransmitter.isActiveAndEnabled ||
                !radar.Transmitter.isActiveAndEnabled ||
                !radar.Transmitter.Transmitting ||
                !radar.TryGetLaunchReturn(out RadarReturn launchReturn))
                return false;

            if (!TrySetLaunchCue(radar.Transmitter, launchReturn))
                return false;

            LaunchRadar = radar;
            TargetReturn = LaunchReturn = launchReturn;
            TargetVelocity = Vector3.zero;
            HasTargetVelocity = SeekerActive = Terminal = false;
            return true;
        }
    }
}