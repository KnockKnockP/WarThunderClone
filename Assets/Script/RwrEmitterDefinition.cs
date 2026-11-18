using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal struct RwrEmitterDefinition
    {
        [SerializeField] private RadarFamily family;
        internal RadarFamily Family => family;

        [SerializeField] private string code;
        [SerializeField] private RwrThreatDomain domain;
        [SerializeField] private bool detectTracking, warnOnActiveSeeker;

        internal RwrEmitterDefinition(RadarFamily family,
                                      string code,
                                      RwrThreatDomain domain,
                                      bool detectTracking,
                                      bool warnOnActiveSeeker)
        {
            this.family = family;
            this.code = code;
            this.domain = domain;
            this.detectTracking = detectTracking;
            this.warnOnActiveSeeker = warnOnActiveSeeker;
        }

        internal RwrThreatAssessment Assess(RadarEmissionState emissionState)
        {
            RwrThreatState state = emissionState switch
            {
                RadarEmissionState.MissileIllumination when detectTracking => RwrThreatState.Launch,
                RadarEmissionState.Search or RadarEmissionState.Track or RadarEmissionState.Illuminate when warnOnActiveSeeker => RwrThreatState.Launch,
                RadarEmissionState.Track or RadarEmissionState.Illuminate when detectTracking => RwrThreatState.Track,
                _ => RwrThreatState.Search
            };
            return new RwrThreatAssessment(code,
                                           domain,
                                           state,
                                           true);
        }
    }
}