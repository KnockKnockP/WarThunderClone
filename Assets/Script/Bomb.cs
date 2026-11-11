using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Bomb : WeaponScript
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody;
        
        [Header("Ballistics"), Min(0f), SerializeField] private float referenceArea = 0.05856f;
        [Min(0f), SerializeField] private float dragCoefficient = 0.15f;
        [SerializeField] private LayerMask impactLayers = Physics.DefaultRaycastLayers;

        private bool _released;

        internal override int Ammo => _released ? 0 : 1;

        private float DragAreaPerMass => dragCoefficient * referenceArea / rigidbody.mass;

        internal Vector3 ReleasePosition => rigidbody.worldCenterOfMass;

        internal override void FireWeaponStart()
        {
            if (_released)
                return;

            _released = true;
            
            rigidbody.useGravity = true;
            rigidbody.linearDamping = 0f;
            rigidbody.isKinematic = false;
        }

        private void FixedUpdate()
        {
            if (_released)
                rigidbody.AddForce(Ballistics.GetDragAcceleration(rigidbody.position,
                                                                  rigidbody.linearVelocity,
                                                                  DragAreaPerMass), ForceMode.Acceleration);
        }
        
        internal bool TryGetImpactPoint(Vector3 releaseVelocity, out Vector3 impactPoint) => Ballistics.TryPredictImpact(rigidbody.position,
                                                                                                                         releaseVelocity,
                                                                                                                         DragAreaPerMass,
                                                                                                                         120f,
                                                                                                                         impactLayers,
                                                                                                                         Owner != null ? Owner : transform,
                                                                                                                         out impactPoint);

        private void OnCollisionEnter(Collision collision)
        {
            if (_released)
                Destroy(gameObject);
            
            Debug.Log("Mk-82 Fuze");
        }
    }
}