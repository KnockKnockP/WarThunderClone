using System.Collections.Generic;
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
        private float _seekerCueRange;

        //s
        [Header("Tracking"), Min(0f), SerializeField] private float trackMemoryTime = 0.75f;
        private Vector3 _trackedDirection;
        private RadarReturn? _lastSeekerReturn;
        private Vector3 _targetVelocity;
        protected bool HasAcquiredTrack => _lastSeekerReturn.HasValue;
        protected RadarReturn? LastSeekerReturn => _lastSeekerReturn;
        private double TrackAge => _lastSeekerReturn.HasValue ? System.Math.Max(0d, Time.timeAsDouble - _lastSeekerReturn.Value.Timestamp) : double.PositiveInfinity;
        protected bool HasTrackMemory => HasAcquiredTrack && TrackAge <= trackMemoryTime;
        protected Vector3 PredictedSeekerPosition => _lastSeekerReturn.Value.PredictPosition(_targetVelocity,
                                                                                             (float)TrackAge,
                                                                                             trackMemoryTime);
        private RadarTrackMode TrackingMode { get; set; }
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

        internal abstract bool TryPrepareLaunch(IRadarFireControl radar);

        internal virtual void ReplaceTarget(RadarReflectionSource previous, RadarReflectionSource replacement)
        {
            _lastSeekerReturn = _lastSeekerReturn?.WithReplacedSource(previous, replacement);
            TrackedReturn = TrackedReturn?.WithReplacedSource(previous, replacement);
            
            receiver.ReplaceTarget(previous, replacement);
            
            if (DataLink != null)
                DataLink.ReplaceTarget(previous, replacement);
        }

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
            _seekerCueRange = Vector3.Distance(radarReturn.Position, receiver.transform.position);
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
            _seekerCueRange = Vector3.Distance(position, receiver.transform.position);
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

            bool hadTrackMemory = HasTrackMemory;
            UpdatePrediction();
            UpdateGimbal();
            if (OwnsSeekerTransmitter)
                SeekerTransmitter.SimulateIllumination(receiver.Owner);
            receiver.Simulate(SeekerTransmitter,
                              null,
                              true);

            RadarReturn? radarReturn = GetBestReturn();
            if (!radarReturn.HasValue)
            {
                if (HasRadarSource)
                    LoseTrack();
                
                return;
            }

            HasRadarSource = true;
            TrackedReturn = radarReturn;
            RadarSourceDirection = radarReturn.Value.Direction;
            if (_lastSeekerReturn.HasValue && _lastSeekerReturn.Value.Source == radarReturn.Value.Source)
            {
                double elapsed = radarReturn.Value.Timestamp - _lastSeekerReturn.Value.Timestamp;
                if (elapsed > 0d)
                    _targetVelocity = (radarReturn.Value.Position - _lastSeekerReturn.Value.Position) / (float)elapsed;
            }
            else
                _targetVelocity = radarReturn.Value.Source.Velocity;

            _lastSeekerReturn = radarReturn;
            UpdateTrack(hadTrackMemory);
            UpdatePrediction();
        }

        protected override void UpdateGuidance()
        {
            if (HasRadarSource)
            {
                SetGuidanceAcceleration(Vector3.Cross(RadarSourceAngularVelocity, aeroBody.Velocity) * pnValue);
                return;
            }

            if (!HasTrackMemory)
                return;

            Vector3 offset = PredictedSeekerPosition - transform.position;
            if (offset.sqrMagnitude < 1f)
                return;

            Vector3 relativeVelocity = _targetVelocity - aeroBody.Velocity, angularVelocity = Vector3.Cross(offset, relativeVelocity) / offset.sqrMagnitude;
            SetGuidanceAcceleration(Vector3.Cross(angularVelocity, aeroBody.Velocity) * pnValue);
        }

        private RadarReturn? GetBestReturn()
        {
            Vector3 position = HasTrackMemory ? PredictedSeekerPosition : receiver.transform.position + _seekerCueDirection * _seekerCueRange;
            RadarReturn? radarReturn = null;
            if (TrackingMode == RadarTrackMode.Pulse)
                radarReturn = GetBestReturn(receiver.PulseReturns, position);

            Vector3 recoveryPosition = radarReturn?.Position ?? position;
            float? radialVelocity = radarReturn?.RadialVelocity ?? _lastSeekerReturn?.RadialVelocity;
            RadarReturn? dopplerReturn = GetBestReturn(receiver.Returns,
                                                       recoveryPosition,
                                                       radialVelocity);
            if (dopplerReturn.HasValue)
            {
                TrackingMode = RadarTrackMode.PulseDoppler;
                return dopplerReturn;
            }

            TrackingMode = RadarTrackMode.Pulse;
            return radarReturn ?? GetBestReturn(receiver.PulseReturns, position);
        }

        private RadarReturn? GetBestReturn(IReadOnlyList<RadarReturn> returns,
                                           Vector3 position,
                                           float? radialVelocity = null)
        {
            float bestVelocityDifference = float.PositiveInfinity;
            double bestPower = double.NegativeInfinity;
            RadarReturn? bestReturn = null;
            foreach (RadarReturn radarReturn in returns)
            {
                float velocityDifference = radialVelocity.HasValue ? Mathf.Abs(radarReturn.RadialVelocity - radialVelocity.Value) : 0f;
                bool outsideVelocityGate = radialVelocity.HasValue && velocityDifference > receiver.RadialVelocityGate;
                if (outsideVelocityGate || velocityDifference > bestVelocityDifference)
                    continue;

                Vector3 toPosition = position - radarReturn.AntennaPosition;
                const float trackingRangeGate = 1000f;
                bool withinGate = Vector3.Angle(toPosition, radarReturn.Direction) <= receiver.Fov * 0.5f &&
                                  Mathf.Abs(radarReturn.Range - toPosition.magnitude) <= trackingRangeGate;
                if (!withinGate || !IsWithinGimbalLimits(radarReturn.Direction))
                    continue;

                bool hasWeakerTiedReturn = velocityDifference == bestVelocityDifference && radarReturn.ReceivedPower <= bestPower;
                if (hasWeakerTiedReturn)
                    continue;

                bestVelocityDifference = velocityDifference;
                bestPower = radarReturn.ReceivedPower;
                bestReturn = radarReturn;
            }

            return bestReturn;
        }

        private void UpdatePrediction()
        {
            if (!HasRadarSource)
            {
                PredictedRadarSourceDirection = _seekerCueDirection;
                return;
            }

            PredictedRadarSourceDirection = SeekerTrackingMath.PredictDirection(_trackedDirection,
                                                                                RadarSourceAngularVelocity,
                                                                                Time.fixedDeltaTime);
        }

        private void UpdateTrack(bool hadRadarSource)
        {
            if (!hadRadarSource)
            {
                _trackedDirection = RadarSourceDirection;
                RadarSourceAngularVelocity = Vector3.zero;
                return;
            }

            const float trackingResponseTime = 0.05f;
            (_trackedDirection, RadarSourceAngularVelocity) = SeekerTrackingMath.FilterTrack(PredictedRadarSourceDirection,
                                                                                             RadarSourceDirection,
                                                                                             RadarSourceAngularVelocity,
                                                                                             trackingResponseTime,
                                                                                             Time.fixedDeltaTime);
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
            HasRadarSource = false;
            TrackedReturn = null;
            receiver.ClearReturns();
        }

        protected void ClearSeekerTrack()
        {
            HasRadarSource = false;
            TrackedReturn = null;
            _lastSeekerReturn = null;
            _targetVelocity = Vector3.zero;
            TrackingMode = RadarTrackMode.PulseDoppler;
            _trackedDirection = RadarSourceDirection = RadarSourceAngularVelocity = Vector3.zero;
            PredictedRadarSourceDirection = _hasSeekerCue ? _seekerCueDirection : Vector3.zero;
            receiver.ClearReturns();
        }
    }
}