using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Bullet : MonoBehaviour
    {
        internal const float ProjectileLifetime = 5f;

        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;
        [SerializeField] private Collider collider = null;
        private EntityId _colliderId;
        private float _damage;
        private bool _hit;

        [Header("Impact"), SerializeField] private BulletImpactEffect impactEffectPrefab = null;
        [Min(0.1f), SerializeField] private float impactScale = 1f;

        private void Awake()
        {
            collider.hasModifiableContacts = true;
            _colliderId = collider.GetEntityId();
        }

        private void OnEnable() => BulletContacts.Register(_colliderId);

        private void OnCollisionEnter(Collision collision)
        {
            if (_hit)
                return;

            _hit = true;
            impactEffectPrefab.Spawn(collision, impactScale);

            IHealth health = collision.collider.GetComponentInParent<IHealth>();
            if (health != null)
                health.CurrentHealth -= _damage;

            Destroy(gameObject);
        }

        private void OnDisable() => BulletContacts.Unregister(_colliderId);

        internal void Initialize(Vector3 velocity,
                                 float damage,
                                 Transform ignore)
        {
            _damage = damage;

            rigidbody.linearVelocity = velocity;
            GameManager.Instance.RegisterProjectile(transform, ignore);

            Destroy(gameObject, ProjectileLifetime);
        }
    }
}