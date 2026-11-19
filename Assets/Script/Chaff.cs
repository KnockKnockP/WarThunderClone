using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Chaff : MonoBehaviour
    {
        [SerializeField] private Rigidbody rigidbody = null;
        //s
        [Min(0.1f), SerializeField] private float lifetime = 5f;

        private void Awake() => Destroy(gameObject, lifetime);

        internal void Initialize(Vector3 releaseVelocity) => rigidbody.linearVelocity = releaseVelocity;
    }
}