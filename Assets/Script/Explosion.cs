using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Explosion : MonoBehaviour
    {
        [Min(0.1f), SerializeField] private float lifetime = 5f;
        [SerializeField] private LayerMask damageLayers = default, blockingLayers = default;

        private void Awake() => Destroy(gameObject, lifetime);

        //AI
        internal void Explode(Vector3 position,
                              float radius,
                              float damage,
                              float visualScale,
                              bool useDamageFalloff = true,
                              WeaponScript weapon = null)
        {
            Explosion effect = Instantiate(this,
                                           position,
                                           Quaternion.identity);
            effect.transform.localScale = Vector3.one * visualScale;

            effect.ApplyDamage(radius,
                               damage,
                               useDamageFalloff,
                               weapon);
        }

        //AI
        private void ApplyDamage(float radius,
                                 float damage,
                                 bool useDamageFalloff,
                                 WeaponScript weapon)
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
                bool isNearestPoint = !targets.TryGetValue(health, out Vector3 nearest) || (point - origin).sqrMagnitude < (nearest - origin).sqrMagnitude;
                if (isNearestPoint)
                    targets[health] = point;
            }

            foreach (KeyValuePair<IHealth, Vector3> target in targets)
            {
                bool hasBlockingHit = Physics.Linecast(origin,
                                                       target.Value,
                                                       out RaycastHit hit,
                                                       blockingLayers,
                                                       QueryTriggerInteraction.Ignore);
                bool blockedByOtherObject = hasBlockingHit && hit.collider.GetComponentInParent<IHealth>() != target.Key;
                if (blockedByOtherObject)
                    continue;

                float multiplier = useDamageFalloff ? Mathf.Clamp01(1f - Vector3.Distance(origin, target.Value) / radius) : 1f, previousHealth = target.Key.CurrentHealth;
                target.Key.CurrentHealth -= damage * multiplier;
                
                if (weapon != null &&
                    target.Key.CurrentHealth < previousHealth &&
                    target.Key is AircraftScript aircraft)
                    GameManager.Instance.OnAircraftHit(weapon.Owner,
                                                       weapon.Weapon,
                                                       aircraft);
            }
        }
    }
}