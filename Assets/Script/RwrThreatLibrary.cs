using System;
using UnityEngine;

namespace WarThunderClone
{
    [CreateAssetMenu(fileName = "RwrThreatLibrary", menuName = "WarThunderClone/RWR Threat Library")]
    internal sealed class RwrThreatLibrary : ScriptableObject
    {
        [SerializeField] private RwrEmitterDefinition[] emitters = Array.Empty<RwrEmitterDefinition>();

        internal RwrThreatAssessment Assess(RadarFamily family, RadarEmissionState emissionState)
        {
            foreach (RwrEmitterDefinition emitter in emitters)
                if (emitter.Family == family)
                    return emitter.Assess(emissionState);

            return RwrThreatAssessment.Unknown;
        }
    }
}