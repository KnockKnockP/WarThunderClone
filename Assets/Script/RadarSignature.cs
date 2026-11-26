namespace WarThunderClone
{
    internal readonly struct RadarSignature
    {
        internal RadarFamily Family { get; }
        //Hz
        internal double Frequency { get; }
        internal RadarEmissionState State { get; }
        internal bool ContinuousWave { get; }

        internal RadarSignature(RadarFamily family,
                                 double frequency,
                                 RadarEmissionState state,
                                 bool continuousWave)
        {
            Family = family;
            Frequency = frequency;
            State = state;
            ContinuousWave = continuousWave;
        }
    }
}