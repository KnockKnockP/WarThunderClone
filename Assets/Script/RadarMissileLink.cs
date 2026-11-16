namespace WarThunderClone
{
    internal readonly struct RadarMissileLink
    {
        internal RadarMissile Missile { get; }
        internal RadarReflectionSource Source { get; }

        internal RadarMissileLink(RadarMissile missile, RadarReflectionSource source)
        {
            Missile = missile;
            Source = source;
        }
    }
}