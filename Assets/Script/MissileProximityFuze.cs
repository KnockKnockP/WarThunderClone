using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class MissileProximityFuze
    {
        private static Dictionary<Collider, Vector3> _previousTargetPositions = new(), _targetPositions = new();
        private static double _sampleTime = double.NegativeInfinity;
        private static float _maximumTargetTravel;

        private Vector3 _previousPosition;
        private double _previousTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTargets()
        {
            _previousTargetPositions.Clear();
            _targetPositions.Clear();
            _sampleTime = double.NegativeInfinity;
            _maximumTargetTravel = 0f;
        }

        private static void SampleTargets()
        {
            double time = Time.fixedTimeAsDouble;
            if (_sampleTime == time)
                return;

            (_previousTargetPositions, _targetPositions) = (_targetPositions, _previousTargetPositions);
            _targetPositions.Clear();
            _maximumTargetTravel = 0f;
            _sampleTime = time;

            // Share one motion sample per physics step across all launched missiles.
            foreach (Collider collider in UnityEngine.Object.FindObjectsByType<Collider>())
            {
                if (!collider.enabled || collider.isTrigger)
                    continue;

                Vector3 position = collider.transform.position;
                _targetPositions.Add(collider, position);
                if (_previousTargetPositions.TryGetValue(collider, out Vector3 previous))
                    _maximumTargetTravel = Mathf.Max(_maximumTargetTravel, Vector3.Distance(previous, position));
            }
        }

        private static bool TryGetHitFraction(Collider collider,
                                              Vector3 start,
                                              Vector3 end,
                                              float radius,
                                              LayerMask layers,
                                              out float fraction)
        {
            fraction = 0f;
            if ((collider.ClosestPoint(start) - start).sqrMagnitude <= radius * radius)
                return true;

            Vector3 travel = end - start;
            float distance = travel.magnitude;
            if (distance == 0f)
                return false;

            Ray ray = new(start, travel / distance);
            RaycastHit[] hits;
            if (radius > 0f)
                hits = Physics.SphereCastAll(ray,
                                             radius,
                                             distance,
                                             layers,
                                             QueryTriggerInteraction.Ignore);
            else
                hits = Physics.RaycastAll(ray,
                                          distance,
                                          layers,
                                          QueryTriggerInteraction.Ignore);

            fraction = float.PositiveInfinity;
            foreach (RaycastHit hit in hits)
                if (hit.collider == collider)
                    fraction = Mathf.Min(fraction, hit.distance / distance);

            return !float.IsPositiveInfinity(fraction);
        }

        internal void Initialize(Vector3 position)
        {
            SampleTargets();
            _previousPosition = position;
            _previousTime = Time.fixedTimeAsDouble;
        }

        internal bool TryGetDetonationPosition(Vector3 position,
                                               double armingTime,
                                               float radius,
                                               LayerMask layers,
                                               Transform missile,
                                               Transform owner,
                                               out Vector3 detonationPosition)
        {
            SampleTargets();
            
            Vector3 previous = _previousPosition;
            double previousTime = _previousTime, time = Time.fixedTimeAsDouble;
            _previousPosition = position;
            _previousTime = time;
            detonationPosition = position;
            if (time < armingTime)
                return false;

            double duration = time - previousTime;
            float armedFraction = duration > 0d ? Mathf.Clamp01((float)((armingTime - previousTime) / duration)) : 1f;
            Vector3 start = Vector3.Lerp(previous,
                                         position,
                                         armedFraction);
            float remainingFraction = 1f - armedFraction,
                  broadphaseRadius = radius + _maximumTargetTravel * remainingFraction,
                  earliestFraction = float.PositiveInfinity;
            foreach (Collider collider in Physics.OverlapCapsule(start,
                                                                 position,
                                                                 broadphaseRadius,
                                                                 layers,
                                                                 QueryTriggerInteraction.Ignore))
            {
                bool belongsToMissile = collider.transform.IsChildOf(missile), belongsToOwner = owner != null && collider.transform.IsChildOf(owner);
                if (belongsToMissile || belongsToOwner)
                    continue;

                Vector3 targetTravel = Vector3.zero;
                bool hadTarget = _previousTargetPositions.TryGetValue(collider, out Vector3 previousTarget), hasTarget = _targetPositions.TryGetValue(collider, out Vector3 currentTarget);
                if (hadTarget && hasTarget)
                    targetTravel = (currentTarget - previousTarget) * remainingFraction;

                // Sweep translation between samples; orientation and shape use the current collider.
                Vector3 relativeStart = start + targetTravel;
                bool hasHit = TryGetHitFraction(collider,
                                                relativeStart,
                                                position,
                                                radius,
                                                layers,
                                                out float fraction);
                if (!hasHit || fraction >= earliestFraction)
                    continue;

                earliestFraction = fraction;
                // Keep the burst in this same pose so the instantaneous blast query also hits.
                detonationPosition = Vector3.Lerp(relativeStart,
                                                  position,
                                                  fraction);
            }

            return !float.IsPositiveInfinity(earliestFraction);
        }
    }
}