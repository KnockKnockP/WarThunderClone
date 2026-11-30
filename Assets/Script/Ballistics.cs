using UnityEngine;

namespace WarThunderClone
{
    internal static class Ballistics
    {
        //AI
        internal static Vector3 GetDragAcceleration(Vector3 position,
                                                    Vector3 velocity,
                                                    float dragAreaPerMass)
        {
            if (dragAreaPerMass <= 0f)
                return Vector3.zero;

            const float seaLevelAirDensity = 1.225f;
            float density = Atmosphere.GetDensityRatio(position.y) * seaLevelAirDensity;
            return -velocity * (density * dragAreaPerMass * velocity.magnitude * 0.5f);
        }

        //AI
        internal static bool TryPredictImpact(Vector3 position,
                                              Vector3 velocity,
                                              float dragAreaPerMass,
                                              float maximumTime,
                                              int layerMask,
                                              Transform ignore,
                                              out Vector3 impactPoint)
        {
            impactPoint = default;
            for (float elapsed = 0f; elapsed < maximumTime;)
            {
                float step = Mathf.Min(Time.fixedDeltaTime, maximumTime - elapsed);
                Vector3 previous = position;

                velocity += GetAcceleration(position,
                                            velocity,
                                            dragAreaPerMass) * step;
                position += velocity * step;
                elapsed += step;

                Vector3 segment = position - previous;
                float distance = segment.magnitude;
                if (distance == 0f)
                    continue;

                RaycastHit[] hits = Physics.RaycastAll(previous,
                                                       segment / distance,
                                                       distance,
                                                       layerMask,
                                                       QueryTriggerInteraction.Ignore);

                bool hasHit = false;
                RaycastHit closest = default;
                foreach (RaycastHit hit in hits)
                {
                    bool belongsToIgnoredObject = hit.collider.transform.IsChildOf(ignore);
                    if (belongsToIgnoredObject)
                        continue;

                    bool isFartherHit = hasHit && hit.distance >= closest.distance;
                    if (isFartherHit)
                        continue;

                    closest = hit;
                    hasHit = true;
                }

                if (hasHit)
                {
                    impactPoint = closest.point;
                    return true;
                }
            }

            return false;
        }
        
        //AI
        private static Vector3 GetAcceleration(Vector3 position,
                                               Vector3 velocity,
                                               float dragAreaPerMass) => Physics.gravity + GetDragAcceleration(position,
                                                                                                                    velocity,
                                                                                                                    dragAreaPerMass);
    }
}