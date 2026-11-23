using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Bullet : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;
        private float _damage;
        private bool _hit;

        [Header("Impact"), SerializeField] private BulletImpactEffect impactEffectPrefab = null;
        [Min(0.1f), SerializeField] private float impactScale = 1f;
        
        //s
        [Header("Bullet"), Min(0.1f), SerializeField] private float lifeTime = 5f;
        internal float LifeTime => lifeTime;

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

        internal void Initialize(Vector3 velocity,
                                 float damage,
                                 Transform ignore)
        {
            _damage = damage;

            rigidbody.linearVelocity = velocity;
            GameManager.Instance.RegisterProjectile(transform, ignore);

            Destroy(gameObject, lifeTime);
        }
    }
}