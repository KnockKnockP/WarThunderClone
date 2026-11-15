namespace WarThunderClone
{
    internal sealed class Aim7MScript : RadarMissile
    {
        protected override bool CanReceive => base.CanReceive && Transmitter.Illuminating;

        internal override bool TryPrepareLaunch(AircraftRadar radar)
        {
            if (radar == null ||
                !radar.isActiveAndEnabled ||
                radar.Mode != RadarMode.Stt ||
                !radar.AcquiredReturn.HasValue ||
                !radar.Transmitter.isActiveAndEnabled ||
                !radar.Transmitter.Transmitting ||
                !radar.Transmitter.Illuminating)
                return false;

            return TrySetLaunchCue(radar.Transmitter, radar.AcquiredReturn.Value);
        }
    }
}