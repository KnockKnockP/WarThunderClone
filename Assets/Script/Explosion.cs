using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Explosion : MonoBehaviour
    {
        [Min(0.1f), SerializeField] private float lifetime = 5f;
        [SerializeField] private LayerMask damageLayers, blockingLayers;

        private void Awake() => Destroy(gameObject, lifetime);

        internal void Explode(Vector3 position,
                              float radius,
                              float damage,
                              float visualScale)
        {
            Explosion effect = Instantiate(this,
                                           position,
                                           Quaternion.identity);
            effect.transform.localScale = Vector3.one * visualScale;
            
            effect.ApplyDamage(radius, damage);
        }

        private void ApplyDamage(float radius, float damage)
        {
            Vector3 origin = transform.position;
            Dictionary<IHealth, Vector3> targets = new();
            
            foreach (Collider collider in Physics.OverlapSphere(origin,
                                                                radius,
                                                                damageLayers,
                                                                QueryTriggerInteraction.Ignore))
            {
                IHealth health = collider.GetComponentInParent<IHealth>();
                if (health == null)
                    continue;

                Vector3 point = collider.ClosestPoint(origin);
                if (!targets.TryGetValue(health, out Vector3 nearest) || (point - origin).sqrMagnitude < (nearest - origin).sqrMagnitude)
                    targets[health] = point;
            }

            foreach (KeyValuePair<IHealth, Vector3> target in targets)
            {
                if (Physics.Linecast(origin,
                                     target.Value,
                                     out RaycastHit hit,
                                     blockingLayers,
                                     QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<IHealth>() != target.Key)
                    continue;

                float distance = Vector3.Distance(origin, target.Value);
                target.Key.CurrentHealth -= damage * Mathf.Clamp01(1f - distance / radius);
            }
        }
    }
}