using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftWreck : MonoBehaviour
    {
        private Rigidbody _body;
        private Explosion _explosionPrefab;

        private void OnCollisionEnter(Collision collision) => Settle(collision);

        private void OnCollisionStay(Collision collision) => Settle(collision);

        internal void Initialize(Rigidbody body,
                                 GameObject burningEffectPrefab,
                                 Explosion explosionPrefab)
        {
            _body = body;
            _explosionPrefab = explosionPrefab;
            _body.useGravity = true;
            
            Instantiate(burningEffectPrefab, transform);
        }

        internal void Settle(Collision collision)
        {
            if (collision.gameObject.layer != LayerMask.NameToLayer("World") || _body.isKinematic)
                return;

            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.isKinematic = true;

            const float explosionVisualScale = 30f, surfaceOffset = 0.5f;
            ContactPoint contact = collision.GetContact(0);
            Explosion explosion = Instantiate(_explosionPrefab,
                                              contact.point + contact.normal * surfaceOffset,
                                              Quaternion.identity);
            explosion.transform.localScale = Vector3.one * explosionVisualScale;
        }
    }
}