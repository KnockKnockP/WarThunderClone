using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AeroBody : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody;

        //m^2
        [Header("Aerodynamics"), Min(0f), SerializeField] private float referenceArea = 52.5f;
        
        [Min(0f), SerializeField] private float liftSlope = 3.5f,
                                                sideSlope = 1f,
        //Per radian
                                                maximumLiftCoefficient = 1.5f,
                                                zeroLiftDrag = 0.02f,
                                                inducedDrag = 0.15f;

        //N
        internal float Thrust;

        internal void Simulate()
        {
            Vector3 velocity = rigidbody.linearVelocity;
            float speed = velocity.magnitude;
            if (speed < 1f)
                return;
            
            Vector3 local = Quaternion.Inverse(rigidbody.rotation) * velocity;
            float alpha = Mathf.Atan2(-local.y, local.z),
                  beta = Mathf.Atan2(local.x, local.z),
                  density = 1.225f * Mathf.Exp(-rigidbody.position.y / 8500f),
                  pressure = 0.5f * density * speed * speed * referenceArea,
                  lift = Mathf.Clamp(liftSlope * alpha,
                                     -maximumLiftCoefficient,
                                     maximumLiftCoefficient),
                  drag = zeroLiftDrag + inducedDrag * lift * lift;

            Vector3 direction = velocity / speed,
                    liftAxis = Vector3.ProjectOnPlane(rigidbody.rotation * Vector3.up, direction).normalized,
                    sideAxis = Vector3.ProjectOnPlane(rigidbody.rotation * Vector3.right, direction).normalized,
                    force = liftAxis * (pressure * lift) -
                            direction * (pressure * drag) -
                            sideAxis * (pressure * sideSlope * beta) +
                            rigidbody.rotation * Vector3.forward * Thrust +
                            Physics.gravity * rigidbody.mass;
            
            rigidbody.AddForce(force);
        }
    }
}