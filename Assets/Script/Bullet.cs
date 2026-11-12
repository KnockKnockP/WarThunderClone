using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Bullet : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Collider collider;
        [SerializeField] private Rigidbody rigidbody;
        private float _damage;
        private float Radius => ((SphereCollider)collider).radius * Mathf.Max(transform.lossyScale.x,
                                                                               transform.lossyScale.y,
                                                                               transform.lossyScale.z);
        //s
        [Header("Bullet"), Min(0.1f), SerializeField] private float lifeTime = 5f;
        internal float LifeTime => lifeTime;

        private void OnCollisionEnter(Collision collision)
        {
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