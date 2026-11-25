namespace WarThunderClone
{
    internal struct IrSignalHistory
    {
        internal float SmoothedSignal { get; set; }
        internal double LastObservedTime { get; set; }
        internal double RejectedUntil { get; set; }
        internal bool WasRising { get; set; }
    }
}