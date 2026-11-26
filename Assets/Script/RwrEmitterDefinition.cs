using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal struct RwrEmitterDefinition
    {
        [SerializeField] private RadarFamily family;
        //Hz
        [SerializeField] private Vector2 frequencyRangeHz;

        [SerializeField] private string code;
        [SerializeField] private RwrThreatDomain domain;
        [SerializeField] private bool detectTracking,
                                      warnOnActiveSeeker,
                                      warnOnIllumination;

        private RwrEmitterDefinition(RadarFamily family,
                                      Vector2 frequencyRangeHz,
                                      string code,
                                      RwrThreatDomain domain,
                                      bool detectTracking,
                                      bool warnOnActiveSeeker,
                                      bool warnOnIllumination)
        {
            this.family = family;
            this.frequencyRangeHz = frequencyRangeHz;
            this.code = code;
            this.domain = domain;
            this.detectTracking = detectTracking;
            this.warnOnActiveSeeker = warnOnActiveSeeker;
            this.warnOnIllumination = warnOnIllumination;
        }

        internal bool Matches(RadarSignature signature) => signature.Family == family &&
                                                           signature.Frequency >= frequencyRangeHz.x &&
                                                           signature.Frequency <= frequencyRangeHz.y;

        internal RwrThreatAssessment Assess(RadarSignature signature)
        {
            bool launchWarning = warnOnActiveSeeker || (signature.ContinuousWave && warnOnIllumination),
                 tracking = detectTracking && signature.State is RadarEmissionState.Track or RadarEmissionState.Illuminate;
            RwrThreatState state = launchWarning ? RwrThreatState.Launch :
                                                   tracking ? RwrThreatState.Track : RwrThreatState.Search;
            return new RwrThreatAssessment(code,
                                           domain,
                                           state,
                                           true);
        }
    }
}