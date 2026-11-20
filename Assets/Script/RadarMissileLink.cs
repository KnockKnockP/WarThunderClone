namespace WarThunderClone
{
    internal readonly struct RadarMissileLink
    {
        internal RadarMissile Missile { get; }
        internal RadarReflectionSource Source { get; }
        internal int Number { get; }
        internal float? CountdownSeconds
        {
            get
            {
                if (!Missile.ShowLinkCountdown)
                    return null;

                float seconds = Missile.TimeToPitbull;
                return float.IsPositiveInfinity(seconds) ? null : seconds;
            }
        }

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