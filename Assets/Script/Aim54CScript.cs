using System;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Aim54CScript : RadarMissile
    {
        [Header("ARH"), SerializeField] private RadarTransmitter activeTransmitter = null;
        //m
        [Min(0f), SerializeField] private float activeRange = 18520f;
        internal RadarTransmitter ActiveTransmitter => activeTransmitter;
        internal bool SeekerActive { get; private set; }
        internal bool Terminal { get; private set; }
        
        private int _dataLinkGeneration;
        private double _nextDataLinkTime;
        internal AircraftRadar LaunchRadar { get; private set; }
        internal RadarReturn? LaunchReturn { get; private set; }

        //s
        [Header("Midcourse"), Min(0f), SerializeField] private float targetMemoryTime = 20f;
        private double TargetAge => TargetReturn.HasValue ? Math.Max(0d, Time.timeAsDouble - TargetReturn.Value.Timestamp) : double.PositiveInfinity;
        internal RadarReturn? TargetReturn { get; private set; }
        internal bool HasTargetMemory => TargetReturn.HasValue && TargetAge <= targetMemoryTime;
        internal bool HasTargetVelocity { get; private set; }
        //m/s
        internal Vector3 TargetVelocity { get; private set; }
        //m
        internal Vector3 PredictedTargetPosition => TargetReturn.HasValue ? TargetReturn.Value.Position + TargetVelocity * (float)Math.Min(TargetAge, targetMemoryTime) : transform.position;

        protected override RadarTransmitter SeekerTransmitter => activeTransmitter;
        protected override bool CanReceive => Launched && SeekerActive && base.CanReceive;

        private void OnDisable()
        {
            if (activeTransmitter != null)
                activeTransmitter.Transmitting = activeTransmitter.Illuminating = false;
            
            if (LaunchRadar != null)
                LaunchRadar.UnregisterMissile(this);
            
            ClearSeekerTrack();
        }

        protected override void OnLaunched()
        {
            if (LaunchRadar != null && TargetReturn.HasValue)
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

            if (!HasRadarSource || !TrackedReturn.HasValue)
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
            if (Terminal && HasRadarSource)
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

        protected override bool CanTrackReturn(RadarReturn radarReturn) => TargetReturn.HasValue && radarReturn.Source == TargetReturn.Value.Source;

        protected override void LoseTrack() => ClearSeekerTrack();

        internal override bool CanReceiveDataLink(AircraftRadar radar) => radar != null &&
                                                                          isActiveAndEnabled &&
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

        internal bool TryUpdateTargetReturn(RadarReturn radarReturn)
        {
            if (!Launched ||
                !TargetReturn.HasValue ||
                radarReturn.Source == null ||
                radarReturn.Source != TargetReturn.Value.Source ||
                radarReturn.Range <= 0f ||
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
            if (activeTransmitter == null ||
                !activeTransmitter.isActiveAndEnabled ||
                radar == null ||
                !radar.isActiveAndEnabled ||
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