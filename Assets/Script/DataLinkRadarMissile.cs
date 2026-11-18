using System;
using UnityEngine;

namespace WarThunderClone
{
    internal abstract class DataLinkRadarMissile : RadarMissile
    {
        private int _dataLinkGeneration;
        private double _nextDataLinkTime;
        private bool _dataLinkEnded;
        private AircraftRadar LaunchRadar { get; set; }
        private RadarReturn? LaunchReturn { get; set; }

        //s
        [Header("Midcourse"), Min(0f), SerializeField] private float targetMemoryTime = 20f;
        private double TargetAge => Math.Max(0d, Time.timeAsDouble - TargetReturn.Value.Timestamp);
        private bool HasTargetVelocity { get; set; }
        protected RadarReturn? TargetReturn { get; private set; }
        protected bool HasTargetMemory => TargetReturn.HasValue && TargetAge <= targetMemoryTime;
        protected float TargetMemoryRemaining => (float)Math.Max(0d, targetMemoryTime - TargetAge);
        //m/s
        protected Vector3 TargetVelocity { get; private set; }
        //m
        protected Vector3 PredictedTargetPosition => TargetReturn.Value.Position + TargetVelocity * (float)Math.Min(TargetAge, targetMemoryTime);
        protected virtual Vector3 MidcourseAimPosition => PredictedTargetPosition;

        protected virtual void OnDisable()
        {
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
                TrySetSeekerCue(PredictedTargetPosition);

            base.UpdateSensor();

            if (HasRadarSource)
                TryUpdateTargetReturn(TrackedReturn.Value);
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

            Vector3 offset = MidcourseAimPosition - transform.position;
            if (offset.sqrMagnitude < 1f)
                return;

            Vector3 relativeVelocity = TargetVelocity - aeroBody.Velocity, angularVelocity = Vector3.Cross(offset, relativeVelocity) / offset.sqrMagnitude;
            SetGuidanceAcceleration(Vector3.Cross(angularVelocity, aeroBody.Velocity) * pnValue);
        }

        protected override bool CanTrackReturn(RadarReturn radarReturn) => radarReturn.Source == TargetReturn.Value.Source;

        protected override void LoseTrack() => ClearSeekerTrack();

        protected void EndDataLink()
        {
            _dataLinkEnded = true;

            if (LaunchRadar != null)
                LaunchRadar.UnregisterMissile(this);
        }

        internal override bool CanReceiveDataLink(AircraftRadar radar) => isActiveAndEnabled &&
                                                                         Launched &&
                                                                         !_dataLinkEnded &&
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
            if (!radar.Transmitter.IsEmitting || !radar.TryGetLaunchReturn(out RadarReturn launchReturn))
                return false;

            if (!TrySetLaunchCue(radar.Transmitter, launchReturn))
                return false;

            LaunchRadar = radar;
            TargetReturn = LaunchReturn = launchReturn;
            TargetVelocity = Vector3.zero;
            HasTargetVelocity = _dataLinkEnded = false;
            return true;
        }
    }
}