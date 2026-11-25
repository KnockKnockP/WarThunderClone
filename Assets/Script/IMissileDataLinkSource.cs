namespace WarThunderClone
{
    internal interface IMissileDataLinkSource : IRadarFireControl
    {
        public int DataLinkGeneration { get; }
        public float DataLinkInterval { get; }
        public float ReturnLifetime { get; }

        public void RegisterMissileLink(MissileDataLink dataLink);

        public void UnregisterMissileLink(MissileDataLink dataLink);

        public bool CanSendDataLink(RadarMissile missile);
    }
}