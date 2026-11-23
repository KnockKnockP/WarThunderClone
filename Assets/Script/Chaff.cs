using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Chaff : MonoBehaviour
    {
        [SerializeField] private Rigidbody rigidbody = null;
        private void Awake()
        {
            const float lifetime = 5f;
            Destroy(gameObject, lifetime);
        }

        internal void Initialize(Vector3 releaseVelocity) => rigidbody.linearVelocity = releaseVelocity;
    }
}