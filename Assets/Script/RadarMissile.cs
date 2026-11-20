using UnityEngine;

namespace WarThunderClone
{
    internal abstract class RadarMissile : Missile
    {
        [Header("Dependencies"), SerializeField] private Transform _transform = null;
        [SerializeField] private RadarReceiver receiver = null;
        [SerializeField] private RadarMissileCapabilities capabilities = null;
        [SerializeField] private MissileDataLink dataLink = null;
        protected MissileDataLink DataLink => dataLink;

        //degrees
        [Header("Seeker"), Range(0.01f, 179f), SerializeField] private float foR = 120f;
        //degrees/s
        [Min(0f), SerializeField] private float gimbalSpeed = 20f;
        private bool _hasSeekerCue;
        private Vector3 _seekerCueDirection, _worldSeekerDirection;

        //s
        [Header("Tracking"), Min(0f), SerializeField] private float trackingResponseTime = 0.05f;
        private Vector3 _trackedDirection;
        private Vector3 RadarSourceDirection { get; set; }
        //radians/s
        private Vector3 RadarSourceAngularVelocity { get; set; }
        private Vector3 PredictedRadarSourceDirection { get; set; }
        protected RadarTransmitter Transmitter { get; private set; }
        protected virtual RadarTransmitter SeekerTransmitter => Transmitter;
        protected virtual bool OwnsSeekerTransmitter => false;
        protected virtual bool CanReceive => SeekerTransmitter != null &&
                                             SeekerTransmitter.IsEmitting;
        protected bool HasRadarSource { get; private set; }
        protected RadarReturn? TrackedReturn { get; private set; }
        internal RadarSeekerMode SeekerMode => capabilities.SeekerMode;
        internal bool ShowLinkCountdown => capabilities.ShowLinkCountdown;
        internal virtual RadarReflectionSource IlluminationTarget => null;
        //s
        internal virtual float TimeToPitbull => float.PositiveInfinity;

        private static float GetAngle(Vector3 current, Vector3 target) => Mathf.Atan2(Vector3.Cross(current, target).magnitude, Vector3.Dot(current, target));

        internal abstract bool TryPrepareLaunch(AircraftRadar radar);

        protected bool TrySetLaunchCue(RadarTransmitter transmitter, RadarReturn radarReturn)
        {
            bool seekerReady = !Launched &&
                               isActiveAndEnabled &&
                               receiver.isActiveAndEnabled;
            if (!seekerReady)
                return false;

            Vector3 direction = (radarReturn.Position - receiver.transform.position).normalized;
            if (!IsWithinGimbalLimits(direction))
                return false;

            Transmitter = transmitter;
            _hasSeekerCue = true;
            _seekerCueDirection = _worldSeekerDirection = direction;
            ClearSeekerTrack();
            receiver.transform.rotation = Quaternion.LookRotation(direction, _transform.up);
            return true;
        }

        protected bool TrySetSeekerCue(Vector3 position)
        {
            if (!isActiveAndEnabled)
                return false;

            Vector3 direction = (position - receiver.transform.position).normalized;
            if (direction.sqrMagnitude == 0f)
                return false;

            _hasSeekerCue = true;
            _seekerCueDirection = direction;
            return true;
        }

        protected override void UpdateSensor()
        {
            if (!_hasSeekerCue)
            {
                receiver.ClearReturns();
                return;
            }

            if (!CanReceive)
            {
                LoseTrack();
                if (_hasSeekerCue)
                {
                    UpdatePrediction();
                    UpdateGimbal();
                }
                return;
            }

            bool hadRadarSource = HasRadarSource;
            UpdatePrediction();
            UpdateGimbal();
            if (OwnsSeekerTransmitter)
                SeekerTransmitter.SimulateIllumination(receiver.Owner);
            receiver.Simulate(SeekerTransmitter);

            RadarReturn? radarReturn = GetBestReturn();
            if (!radarReturn.HasValue)
            {
                if (hadRadarSource)
                    LoseTrack();
                
                return;
            }

            HasRadarSource = true;
            TrackedReturn = radarReturn;
            RadarSourceDirection = radarReturn.Value.Direction;
            UpdateTrack(hadRadarSource);
            UpdatePrediction();
        }

        protected override void UpdateGuidance() => SetGuidanceAcceleration(Vector3.Cross(RadarSourceAngularVelocity, aeroBody.Velocity) * pnValue);

        private RadarReturn? GetBestReturn()
        {
            float bestAngle = float.PositiveInfinity;
            RadarReturn? bestReturn = null;
            foreach (RadarReturn radarReturn in receiver.Returns)
            {
                if (!CanTrackReturn(radarReturn))
                    continue;

                float angle = Vector3.Angle(PredictedRadarSourceDirection, radarReturn.Direction);
                if (angle > receiver.Fov * 0.5f || !IsWithinGimbalLimits(radarReturn.Direction))
                    continue;
                
                bool hasLargerError = angle > bestAngle;
                if (hasLargerError)
                    continue;

                bool hasWeakerTiedReturn = angle == bestAngle && radarReturn.ReceivedPower <= bestReturn.Value.ReceivedPower;
                if (hasWeakerTiedReturn)
                    continue;

                bestAngle = angle;
                bestReturn = radarReturn;
            }

            return bestReturn;
        }

        protected abstract bool CanTrackReturn(RadarReturn radarReturn);

        private void UpdatePrediction()
        {
            if (!HasRadarSource)
            {
                PredictedRadarSourceDirection = _seekerCueDirection;
                return;
            }

            float angularSpeed = RadarSourceAngularVelocity.magnitude;
            PredictedRadarSourceDirection = angularSpeed > 0f ? Quaternion.AngleAxis(angularSpeed * Time.fixedDeltaTime * Mathf.Rad2Deg, RadarSourceAngularVelocity / angularSpeed) * _trackedDirection : _trackedDirection;
        }

        private void UpdateTrack(bool hadRadarSource)
        {
            if (!hadRadarSource)
            {
                _trackedDirection = RadarSourceDirection;
                RadarSourceAngularVelocity = Vector3.zero;
                return;
            }

            float retention = trackingResponseTime > 0f ? Mathf.Exp(-Time.fixedDeltaTime / trackingResponseTime) : 0f,
                  directionGain = 1f - retention * retention,
                  rateGain = (1f - retention) * (1f - retention);
            Vector3 axis = Vector3.Cross(PredictedRadarSourceDirection, RadarSourceDirection);
            float sine = axis.magnitude, error = GetAngle(PredictedRadarSourceDirection, RadarSourceDirection);

            _trackedDirection = Vector3.Slerp(PredictedRadarSourceDirection,
                                              RadarSourceDirection,
                                              directionGain);
            if (sine > 0f)
                RadarSourceAngularVelocity += axis / sine * (error * rateGain / Time.fixedDeltaTime);
            RadarSourceAngularVelocity = Vector3.ProjectOnPlane(RadarSourceAngularVelocity, _trackedDirection);
        }

        private void UpdateGimbal()
        {
            Vector3 limitedDirection = Vector3.RotateTowards(_transform.forward,
                                                             PredictedRadarSourceDirection,
                                                             foR * 0.5f * Mathf.Deg2Rad,
                                                             0f);
            _worldSeekerDirection = Vector3.RotateTowards(_worldSeekerDirection,
                                                          limitedDirection,
                                                          gimbalSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime,
                                                          0f);
            _worldSeekerDirection = Vector3.RotateTowards(_transform.forward,
                                                          _worldSeekerDirection,
                                                          foR * 0.5f * Mathf.Deg2Rad,
                                                          0f);
            receiver.transform.rotation = Quaternion.LookRotation(_worldSeekerDirection, _transform.up);
        }

        private bool IsWithinGimbalLimits(Vector3 direction) => direction.sqrMagnitude > 0f && Vector3.Angle(_transform.forward, direction) <= foR * 0.5f;

        protected virtual void LoseTrack()
        {
            _hasSeekerCue = false;
            _seekerCueDirection = Vector3.zero;
            ClearSeekerTrack();
        }

        protected void ClearSeekerTrack()
        {
            HasRadarSource = false;
            TrackedReturn = null;
            _trackedDirection = RadarSourceDirection = RadarSourceAngularVelocity = Vector3.zero;
            PredictedRadarSourceDirection = _hasSeekerCue ? _seekerCueDirection : Vector3.zero;
            receiver.ClearReturns();
        }
    }
}