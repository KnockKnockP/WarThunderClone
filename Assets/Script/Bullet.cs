using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Bullet : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Collider collider;
        [SerializeField] private Rigidbody rigidbody;

        //s
        [Header("Bullet"), Min(0.1f), SerializeField] private float lifeTime = 5f;
        
        private float _damage;

        internal float LifeTime => lifeTime;
        internal float Radius => ((SphereCollider)collider).radius * Mathf.Max(transform.lossyScale.x,
                                                                               transform.lossyScale.y,
                                                                               transform.lossyScale.z);

        internal void Initialize(Vector3 velocity,
                                 float damage,
                                 Transform ignore)
        {
            _damage = damage;

            foreach (Collider ignoreCollider in ignore.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(collider, ignoreCollider);

            rigidbody.linearVelocity = velocity;
            GameManager.Instance.RegisterPlayerProjectile(transform, ignore);
            
            Destroy(gameObject, lifeTime);
        }

        private void OnCollisionEnter(Collision collision)
        {
            IHealth health = collision.collider.GetComponentInParent<IHealth>();
            if (health != null)
                health.CurrentHealth -= _damage;

            Destroy(gameObject);
        }
    }
}