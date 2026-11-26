using System;
using UnityEngine;

namespace WarThunderClone
{
    [CreateAssetMenu(fileName = "RwrThreatLibrary", menuName = "WarThunderClone/RWR Threat Library")]
    internal sealed class RwrThreatLibrary : ScriptableObject
    {
        [SerializeField] private RwrEmitterDefinition[] emitters = Array.Empty<RwrEmitterDefinition>();
        [SerializeField] private bool classifyContinuousWave = false;

        internal RwrThreatAssessment Assess(RadarSignature signature)
        {
            if (signature.State == RadarEmissionState.Off)
                return RwrThreatAssessment.Unknown;

            if (classifyContinuousWave && signature.ContinuousWave)
                return new RwrThreatAssessment("X",
                                               RwrThreatDomain.Unknown,
                                               RwrThreatState.Track,
                                               true);

            foreach (RwrEmitterDefinition emitter in emitters)
                if (emitter.Matches(signature))
                    return emitter.Assess(signature);

            return RwrThreatAssessment.Unknown;
        }
    }
}