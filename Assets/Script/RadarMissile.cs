using UnityEngine;

namespace WarThunderClone
{
    internal abstract class RadarMissile : Missile
    {
        [Header("Dependencies"), SerializeField] private Transform _transform = null;
        [SerializeField] private RadarReceiver receiver = null;

        //degrees
        [Header("Seeker"), Range(0.01f, 179f), SerializeField] private float foR = 120f;
        //degrees/s
        [Min(0f), SerializeField] private float gimbalSpeed = 20f;
        private Vector3 _worldSeekerDirection;

        //s
        [Header("Tracking"), Min(0f), SerializeField] private float trackingResponseTime = 0.05f;
        private bool _hasLaunchCue;
        private Vector3 _trackedDirection;
        protected RadarTransmitter Transmitter { get; private set; }
        protected virtual RadarTransmitter SeekerTransmitter => Transmitter;
        protected virtual bool CanReceive => SeekerTransmitter != null &&
                                             SeekerTransmitter.isActiveAndEnabled &&
                                             SeekerTransmitter.Transmitting;
        internal bool HasRadarSource { get; private set; }
        internal Vector3 RadarSourceDirection { get; private set; }
        //radians/s
        internal Vector3 RadarSourceAngularVelocity { get; private set; }
        internal Vector3 PredictedRadarSourceDirection { get; private set; }

        private static float GetAngle(Vector3 current, Vector3 target) => Mathf.Atan2(Vector3.Cross(current, target).magnitude, Vector3.Dot(current, target));

        internal abstract bool TryPrepareLaunch(AircraftRadar radar);

        protected bool TrySetLaunchCue(RadarTransmitter transmitter, RadarReturn radarReturn)
        {
            if (Launched ||
                !isActiveAndEnabled ||
                !receiver.isActiveAndEnabled ||
                radarReturn.Range <= 0f)
                return false;

            Vector3 direction = (radarReturn.Position - receiver.transform.position).normalized;
            if (!IsWithinGimbalLimits(direction))
                return false;

            Transmitter = transmitter;
            _hasLaunchCue = true;
            ClearTrack();
            _trackedDirection = PredictedRadarSourceDirection = _worldSeekerDirection = direction;
            receiver.transform.rotation = Quaternion.LookRotation(direction, _transform.up);
            return true;
        }

        protected override void UpdateSensor()
        {
            if (!_hasLaunchCue)
            {
                receiver.ClearReturns();
                return;
            }

            if (!CanReceive)
            {
                LoseTrack();
                return;
            }

            bool hadRadarSource = HasRadarSource;
            UpdatePrediction();
            UpdateGimbal();
            receiver.Simulate(SeekerTransmitter);

            RadarReturn? radarReturn = GetBestReturn();
            if (!radarReturn.HasValue)
            {
                if (hadRadarSource)
                    LoseTrack();
                
                return;
            }

            HasRadarSource = true;
            RadarSourceDirection = radarReturn.Value.Direction;
            UpdateTrack(hadRadarSource);
            UpdatePrediction();
        }

        protected override void UpdateGuidance()
        {
            if (HasRadarSource)
                SetGuidanceAcceleration(Vector3.Cross(RadarSourceAngularVelocity, aeroBody.Velocity) * pnValue);
        }

        private RadarReturn? GetBestReturn()
        {
            float bestAngle = float.PositiveInfinity;
            RadarReturn? bestReturn = null;
            foreach (RadarReturn radarReturn in receiver.Returns)
            {
                float angle = Vector3.Angle(PredictedRadarSourceDirection, radarReturn.Direction);
                if (angle > receiver.Fov * 0.5f || !IsWithinGimbalLimits(radarReturn.Direction))
                    continue;
                
                if (angle > bestAngle || (angle == bestAngle &&
                                          bestReturn.HasValue &&
                                          radarReturn.ReceivedPower <= bestReturn.Value.ReceivedPower))
                    continue;

                bestAngle = angle;
                bestReturn = radarReturn;
            }

            return bestReturn;
        }

        private void UpdatePrediction()
        {
            float angularSpeed = RadarSourceAngularVelocity.magnitude;
            PredictedRadarSourceDirection = angularSpeed > 0f ? Quaternion.AngleAxis(angularSpeed * Time.fixedDeltaTime * Mathf.Rad2Deg, RadarSourceAngularVelocity / angularSpeed) * _trackedDirection : _trackedDirection;
        }

        private void UpdateTrack(bool hadRadarSource)
        {
            if (!hadRadarSource || Time.fixedDeltaTime <= 0f)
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

        private void LoseTrack()
        {
            _hasLaunchCue = false;
            ClearTrack();
            receiver.ClearReturns();
        }

        private void ClearTrack()
        {
            HasRadarSource = false;
            _trackedDirection = RadarSourceDirection = RadarSourceAngularVelocity = PredictedRadarSourceDirection = Vector3.zero;
        }
    }
}