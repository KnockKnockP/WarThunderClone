using System;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class MissileDataLink : MonoBehaviour
    {
        [SerializeField] private bool requiresStt = false;
        private AircraftRadar _radar;
        private bool _isOpen;
        private int _generation;
        private float _nextUpdateTime;
        internal RadarMissile Missile { get; private set; }

        //s
        [Header("Midcourse"), Min(0f), SerializeField] private float targetMemoryTime = 20f;
        private double TargetAge => TargetReturn.HasValue ? Math.Max(0d, Time.timeAsDouble - TargetReturn.Value.Timestamp) : double.PositiveInfinity;
        internal RadarReturn? TargetReturn { get; private set; }
        internal RadarReflectionSource Source => TargetReturn?.Source;
        internal Vector3 TargetVelocity { get; private set; }
        internal bool HasTargetMemory => isActiveAndEnabled &&
                                         TargetReturn.HasValue &&
                                         TargetAge <= targetMemoryTime;
        internal float TargetMemoryRemaining => (float)Math.Max(0d, targetMemoryTime - TargetAge);
        internal Vector3 PredictedTargetPosition => TargetReturn.HasValue ? TargetReturn.Value.Position + TargetVelocity * (float)Math.Min(TargetAge, targetMemoryTime) : Vector3.zero;

        private void OnDisable() => Close();

        internal void ReplaceTarget(RadarReflectionSource previous, RadarReflectionSource replacement) => TargetReturn = TargetReturn?.WithReplacedSource(previous, replacement);

        internal void Initialize(RadarMissile missile,
                                 AircraftRadar radar,
                                 RadarReturn launchReturn)
        {
            Close();

            Missile = missile;
            TargetReturn = launchReturn;
            TargetVelocity = Vector3.zero;
            _radar = radar;
            _nextUpdateTime = 0f;
        }

        internal void Open()
        {
            bool hasLinkEndpoints = _radar != null && Missile != null;
            if (!isActiveAndEnabled || !hasLinkEndpoints)
                return;

            bool missileInFlight = Missile.isActiveAndEnabled && Missile.Launched;
            if (!missileInFlight || !TargetReturn.HasValue)
                return;

            _generation = _radar.DataLinkGeneration;
            _isOpen = true;
            _radar.RegisterMissileLink(this);
        }

        internal void Close()
        {
            if (_radar != null)
                _radar.UnregisterMissileLink(this);

            _radar = null;
            _isOpen = false;
        }

        internal bool IsOpen(AircraftRadar radar)
        {
            bool isRegistered = isActiveAndEnabled && _isOpen;
            if (!isRegistered || radar == null)
                return false;

            bool matchesRadarSession = _radar == radar && _generation == radar.DataLinkGeneration;
            if (!matchesRadarSession || Missile == null)
                return false;
            
            return Missile.isActiveAndEnabled && Missile.Launched;
        }

        internal void Receive(AircraftRadar radar, RadarReturn radarReturn)
        {
            if (!IsOpen(radar) || Time.time < _nextUpdateTime)
                return;

            if (requiresStt)
            {
                bool hasRequiredTrack = radar.Mode == RadarMode.Stt && radar.AcquiredReturn?.Source == Source;
                if (!hasRequiredTrack)
                    return;
            }

            double age = Time.timeAsDouble - radarReturn.Timestamp;
            bool isFresh = age >= 0d && age <= radar.ReturnLifetime, canReceiveUpdate = isFresh && radar.CanSendDataLink(Missile);
            if (canReceiveUpdate && TryUpdateTargetReturn(radarReturn))
                _nextUpdateTime = Time.time + radar.DataLinkInterval;
        }

        internal bool TryUpdateTargetReturn(RadarReturn radarReturn)
        {
            if (!TargetReturn.HasValue)
                return false;

            bool isNewerTargetReturn = radarReturn.Source == Source && radarReturn.Timestamp > TargetReturn.Value.Timestamp;
            if (!isNewerTargetReturn)
                return false;

            double elapsed = radarReturn.Timestamp - TargetReturn.Value.Timestamp;
            TargetVelocity = elapsed <= targetMemoryTime ? (radarReturn.Position - TargetReturn.Value.Position) / (float)elapsed : Vector3.zero;
            TargetReturn = radarReturn;
            return true;
        }

        internal bool TryGetGuidanceAcceleration(Vector3 missilePosition,
                                                 Vector3 missileVelocity,
                                                 float navigationConstant,
                                                 out Vector3 acceleration,
                                                 Vector3? aimPosition = null)
        {
            acceleration = Vector3.zero;
            if (!HasTargetMemory)
                return false;

            Vector3 offset = (aimPosition ?? PredictedTargetPosition) - missilePosition;
            if (offset.sqrMagnitude < 1f)
                return false;

            Vector3 relativeVelocity = TargetVelocity - missileVelocity, angularVelocity = Vector3.Cross(offset, relativeVelocity) / offset.sqrMagnitude;
            acceleration = Vector3.Cross(angularVelocity, missileVelocity) * navigationConstant;
            return true;
        }
    }
}