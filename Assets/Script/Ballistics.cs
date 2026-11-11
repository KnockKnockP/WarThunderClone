using UnityEngine;

namespace WarThunderClone
{
    internal static class Ballistics
    {
        private static Vector3 GetAcceleration(Vector3 position,
                                               Vector3 velocity,
                                               float dragAreaPerMass = 0f) => Physics.gravity + GetDragAcceleration(position,
                                                                                                                    velocity,
                                                                                                                    dragAreaPerMass);

        internal static Vector3 GetDragAcceleration(Vector3 position,
                                                    Vector3 velocity,
                                                    float dragAreaPerMass)
        {
            if (dragAreaPerMass <= 0f)
                return Vector3.zero;

            float density = Atmosphere.GetDensityRatio(position.y) * 1.225f;
            return -velocity * (density * dragAreaPerMass * velocity.magnitude * 0.5f);
        }

        internal static bool TryPredictImpact(Vector3 position,
                                              Vector3 velocity,
                                              float dragAreaPerMass,
                                              //float radius,
                                              float maximumTime,
                                              int layerMask,
                                              Transform ignore,
                                              out Vector3 impactPoint)
        {
            impactPoint = default;
            if (maximumTime <= 0f || Time.fixedDeltaTime <= 0f)
                return false;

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
                    if ((ignore != null && hit.collider.transform.IsChildOf(ignore)) || (hasHit && hit.distance >= closest.distance))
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
    }
}