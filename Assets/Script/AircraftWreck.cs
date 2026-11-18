using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftWreck : MonoBehaviour
    {
        private Rigidbody _body;

        private void OnCollisionEnter(Collision collision) => SettleOnGround(collision);

        private void OnCollisionStay(Collision collision) => SettleOnGround(collision);

        internal void Initialize(Rigidbody body, GameObject burningEffectPrefab)
        {
            _body = body;
            _body.useGravity = true;
            Instantiate(burningEffectPrefab, transform);
        }

        private void SettleOnGround(Collision collision)
        {
            if (_body.isKinematic || collision.gameObject.layer != LayerMask.NameToLayer("World"))
                return;

            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.isKinematic = true;
        }
    }
}