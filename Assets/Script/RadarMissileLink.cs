namespace WarThunderClone
{
    internal readonly struct RadarMissileLink
    {
        internal RadarMissile Missile { get; }
        internal RadarReflectionSource Source { get; }
        internal int Number { get; }

        internal RadarMissileLink(RadarMissile missile,
                                  RadarReflectionSource source,
                                  int number)
        {
            Missile = missile;
            Source = source;
            Number = number;
        }
    }
}