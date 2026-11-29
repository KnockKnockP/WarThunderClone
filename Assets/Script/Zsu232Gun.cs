namespace WarThunderClone
{
    internal sealed class Zsu232Gun : Gun
    {
        //rounds/minute, both barrels combined
        protected override float RoundsPerMinute => 2000f;
        protected override float Damage => 15f;
        //m/s
        internal override float MuzzleSpeed => 970f;
    }
}