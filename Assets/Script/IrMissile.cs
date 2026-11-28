using UnityEngine;

namespace WarThunderClone
{
    internal class IrMissile : Missile
    {
        [Header("Dependencies"), SerializeField] private IrSeeker seeker = null;
        internal IrSeeker Seeker => seeker;
        private AircraftRadar _radar;
        internal Vector3? SlavedDirection { private get; set; }

        private void OnEnable() => _radar = GetComponentInParent<AircraftScript>()?.Radar;

        protected override void UpdateSensor() => seeker.Simulate(GetCueDirection());

        protected override void UpdateGuidance() => SetGuidanceAcceleration(Vector3.Cross(seeker.IrSourceAngularVelocity, aeroBody.Velocity) * pnValue);

        private Vector3? GetCueDirection()
        {
            if (Launched)
                return null;

            if (_radar != null &&
                _radar.Mode == RadarMode.Stt &&
                _radar.TryGetLaunchReturn(out RadarReturn radarReturn))
                return (radarReturn.Position - seeker.transform.position).normalized;

            return SlavedDirection;
        }
    }
}