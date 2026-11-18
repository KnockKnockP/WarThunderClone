using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    [DefaultExecutionOrder(100)]
    internal sealed class AircraftAiEngagement : MonoBehaviour
    {
        //m
        private const float ProximityRange = 9260f;

        [Header("Dependencies"), SerializeField] private AircraftScript aircraft = null;
        [SerializeField] private AircraftAiController controller = null;
        private WeaponEngagementCatalog _catalog;
        private readonly List<WeaponEngagementRanges> _availableRanges = new();
        private readonly Dictionary<RadarReflectionSource, AiTargetObservation> _observations = new();

        private void FixedUpdate() => controller.SetPursuitDestination(FindPursuitDestination());

        private void OnDisable() => controller.SetPursuitDestination(null);

        internal void Initialize(WeaponEngagementCatalog catalog)
        {
            _catalog = catalog;
            enabled = true;
        }

        private Vector3? FindPursuitDestination()
        {
            _catalog.GetAvailableRanges(aircraft, _availableRanges);
            if (_availableRanges.Count == 0)
                return null;

            float engagementRangeNmi = 0f;
            foreach (WeaponEngagementRanges range in _availableRanges)
                engagementRangeNmi = Mathf.Max(engagementRangeNmi, range.EngagementRangeNmi);

            CollectObservations();
            Vector3 position = aircraft.transform.position;
            Vector3? destination = null;
            float rangeMetres = UnitConvertor.NauticalMilesToMetres(engagementRangeNmi), nearestDistanceSquared = rangeMetres * rangeMetres;
            foreach (AiTargetObservation observation in _observations.Values)
            {
                float distanceSquared = (observation.Position - position).sqrMagnitude;
                if (distanceSquared > nearestDistanceSquared)
                    continue;

                nearestDistanceSquared = distanceSquared;
                destination = observation.Position;
            }

            return destination;
        }

        private void CollectObservations()
        {
            _observations.Clear();

            AircraftRadar radar = aircraft.Radar;
            if (radar.isActiveAndEnabled)
                foreach (RadarReturn radarReturn in radar.Returns)
                {
                    RadarReflectionSource source = radarReturn.Source;
                    if (source.isActiveAndEnabled && source.Iff == Iff.Blufor)
                        _observations[source] = new AiTargetObservation(radarReturn.Position, radarReturn);
                }

            Vector3 position = aircraft.transform.position;
            foreach (RadarReflectionSource source in RadarReflectionSource.ActiveSources)
            {
                if (source.Iff != Iff.Blufor)
                    continue;

                Vector3 sourcePosition = source.Position;
                if ((sourcePosition - position).sqrMagnitude > ProximityRange * ProximityRange)
                    continue;

                _observations.TryGetValue(source, out AiTargetObservation observation);
                _observations[source] = new AiTargetObservation(sourcePosition, observation.RadarReturn);
            }
        }
    }
}