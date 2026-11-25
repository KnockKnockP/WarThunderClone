namespace WarThunderClone
{
    internal interface IRadarFireControl
    {
        public bool IsActive { get; }
        public RadarTransmitter Transmitter { get; }
        public RadarReturn? TrackedReturn { get; }

        public bool TryGetLaunchReturn(out RadarReturn radarReturn);

        public void AddSemiActiveMissile(SemiActiveRadarMissile missile);
    }
}