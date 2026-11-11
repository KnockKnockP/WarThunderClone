using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Flare : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody;

        //s
        [Header("Flare"), Min(0.1f), SerializeField] private float burnTime = 4f;
        
        [Header("Ballistics"), Min(0f), SerializeField] private float referenceArea = 0.004728f;
        [Min(0f), SerializeField] private float dragCoefficient = 1f;

        private void Awake() => Destroy(gameObject, burnTime);

        private void FixedUpdate() => rigidbody.AddForce(Ballistics.GetDragAcceleration(rigidbody.position,
                                                                                        rigidbody.linearVelocity,
                                                                                        dragCoefficient * referenceArea / rigidbody.mass),
                                                         ForceMode.Acceleration);

        internal void Initialize(Vector3 releaseVelocity) => rigidbody.linearVelocity = releaseVelocity;
    }
}