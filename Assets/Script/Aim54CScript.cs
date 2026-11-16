using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Aim54CScript : RadarMissile
    {
        [Header("Active Radar"), Tooltip("Reserved for ARH handoff; remains silent while using the temporary SARH guidance."), SerializeField] private RadarTransmitter activeTransmitter = null;
        internal RadarTransmitter ActiveTransmitter => activeTransmitter;

        // Observed launch data for the future datalink/midcourse implementation.
        // Do not use LaunchReturn.Source to read the target's live position or velocity.
        internal AircraftRadar LaunchRadar { get; private set; }
        internal RadarReturn? LaunchReturn { get; private set; }

        // Temporary AIM-7M-style guidance until ARH activation and midcourse are implemented.
        protected override bool CanReceive => base.CanReceive && Transmitter.Illuminating;

        internal override bool TryPrepareLaunch(AircraftRadar radar)
        {
            if (activeTransmitter == null ||
                !activeTransmitter.isActiveAndEnabled ||
                radar == null ||
                !radar.isActiveAndEnabled ||
                !radar.Transmitter.isActiveAndEnabled ||
                !radar.Transmitter.Transmitting ||
                !radar.TryGetSelectedReturn(out RadarReturn launchReturn))
                return false;

            if (!TrySetLaunchCue(radar.Transmitter, launchReturn))
                return false;

            LaunchRadar = radar;
            LaunchReturn = launchReturn;
            return true;
        }
    }
}