using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal struct RwrEmitterDefinition
    {
#pragma warning disable CS0649 // Unity deserialization populates these serialized fields.
        [SerializeField] private RadarFamily family;
        //Hz
        [SerializeField] private Vector2 frequencyRangeHz;

        [SerializeField] private string code, trackingCode;
        [SerializeField] private RwrThreatDomain domain;
        [SerializeField] private bool detectTracking,
                                      warnOnActiveSeeker,
                                      warnOnIllumination;
#pragma warning restore CS0649

        internal bool Matches(RadarSignature signature) => signature.Family == family &&
                                                           signature.Frequency >= frequencyRangeHz.x &&
                                                           signature.Frequency <= frequencyRangeHz.y;

        internal RwrThreatAssessment Assess(RadarSignature signature)
        {
            bool launchWarning = warnOnActiveSeeker || (signature.ContinuousWave && warnOnIllumination),
                 tracking = detectTracking && signature.State is RadarEmissionState.Track or RadarEmissionState.Illuminate;
            RwrThreatState state = launchWarning ? RwrThreatState.Launch :
                                                   tracking ? RwrThreatState.Track : RwrThreatState.Search;
            string symbol = tracking && !string.IsNullOrEmpty(trackingCode) ? trackingCode : code;
            return new RwrThreatAssessment(symbol,
                                           domain,
                                           state,
                                           true);
        }
    }
}