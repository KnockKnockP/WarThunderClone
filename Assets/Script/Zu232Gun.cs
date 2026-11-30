namespace WarThunderClone
{
    internal sealed class Zu232Gun : Gun
    {
        //rounds/minute
        protected override float RoundsPerMinute => 2000f;
        protected override float Damage => 12f;
        //m/s
        internal override float MuzzleSpeed => 970f;
    }
}