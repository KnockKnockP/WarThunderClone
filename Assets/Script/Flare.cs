using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Flare : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;
        [SerializeField] private ParticleSystem smokeTrail = null;
        
        //s
        [Header("Flare"), Min(0.1f), SerializeField] private float burnTime = 4f;
        
        [Header("Ballistics"), Min(0f), SerializeField] private float referenceArea = 0.004728f;
        [Min(0f), SerializeField] private float dragCoefficient = 1f;

        private void Awake() => Invoke(nameof(BurnOut), burnTime);

        private void FixedUpdate() => rigidbody.AddForce(Ballistics.GetDragAcceleration(rigidbody.position,
                                                                                        rigidbody.linearVelocity,
                                                                                        dragCoefficient * referenceArea / rigidbody.mass),
                                                         ForceMode.Acceleration);

        private void BurnOut()
        {
            smokeTrail.transform.SetParent(null, true);
            smokeTrail.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            Destroy(gameObject);
        }

        internal void Initialize(Vector3 releaseVelocity) => rigidbody.linearVelocity = releaseVelocity;
    }
}