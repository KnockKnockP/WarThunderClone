using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftAiEngagement : MonoBehaviour
    {
        //m
        private const float ProximityRange = 9260f;

        [Header("Dependencies"), SerializeField] private AircraftScript aircraft = null;

        internal void CollectObservations(Dictionary<RadarReflectionSource, AiTargetObservation> observations)
        {
            observations.Clear();

            AircraftRadar radar = aircraft.Radar;
            if (radar.isActiveAndEnabled)
                foreach (RadarReturn radarReturn in radar.Returns)
                {
                    RadarReflectionSource source = radarReturn.Source;
                    if (source.isActiveAndEnabled && source.Iff == Iff.Blufor)
                        observations[source] = new AiTargetObservation(radarReturn.Position, radarReturn);
                }

            Vector3 position = aircraft.transform.position;
            foreach (RadarReflectionSource source in RadarReflectionSource.ActiveSources)
            {
                if (source.Iff != Iff.Blufor)
                    continue;

                Vector3 sourcePosition = source.Position;
                if ((sourcePosition - position).sqrMagnitude > ProximityRange * ProximityRange)
                    continue;

                observations.TryGetValue(source, out AiTargetObservation observation);
                observations[source] = new AiTargetObservation(sourcePosition, observation.RadarReturn);
            }
        }
    }
}