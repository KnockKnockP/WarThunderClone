namespace WarThunderClone
{
    internal readonly struct RadarMissileLink
    {
        internal MissileDataLink DataLink { get; }
        internal RadarMissile Missile => DataLink.Missile;
        internal RadarReflectionSource Source => DataLink.Source;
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

        internal RadarMissileLink(MissileDataLink dataLink, int number)
        {
            DataLink = dataLink;
            Number = number;
        }
    }
}