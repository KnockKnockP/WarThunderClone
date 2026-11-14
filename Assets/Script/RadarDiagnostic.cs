namespace WarThunderClone
{
    internal struct RadarDiagnostic
    {
        internal RadarReflectionSource Source { get; set; }
        internal RadarReturn Return { get; set; }
        //m^2
        internal float RadarCrossSection { get; set; }
        //Degrees
        internal float Angle { get; set; }
        internal RadarRejectionReason RejectionReason { get; set; }
    }
}