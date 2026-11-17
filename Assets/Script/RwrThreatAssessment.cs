namespace WarThunderClone
{
    internal readonly struct RwrThreatAssessment
    {
        internal static RwrThreatAssessment Unknown => new("U",
                                                           RwrThreatDomain.Unknown,
                                                           RwrThreatState.Search,
                                                           false);

        internal string Code { get; }
        internal RwrThreatDomain Domain { get; }
        internal RwrThreatState State { get; }
        internal bool Identified { get; }

        internal RwrThreatAssessment(string code,
                                     RwrThreatDomain domain,
                                     RwrThreatState state,
                                     bool identified)
        {
            Code = code;
            Domain = domain;
            State = state;
            Identified = identified;
        }
    }
}