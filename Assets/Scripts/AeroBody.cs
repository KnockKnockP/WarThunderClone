using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AeroBody : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody;

        //m^2
        [Header("Aerodynamics"), Min(0f), SerializeField] private float referenceArea = 52.5f;
        
        [Min(0f), SerializeField] private float liftSlope = 5.76f,
                                                sideSlope = 0.86f,
        //Per radian
                                                maximumLiftCoefficient = 1.83f,
                                                zeroLiftDrag = 0.025f,
                                                inducedDrag = 0.076f;
        
        [Header("Control"), Min(0f), SerializeField] private float response = 4f;
        //radians
        [Min(0f), SerializeField] private float maximumTurnRate = 1.05f, maximumSideslip = 0.175f;
        //m/s
        [Min(1f), SerializeField] private float fullControlSpeed = 150f;

        internal float PitchG = 1f,
                       YawG,
                       RollRate,
        //N
                       Thrust;

        internal void Simulate()
        {
            Vector3 velocity = rigidbody.linearVelocity;
            float speed = velocity.magnitude;
            if (speed < 1f)
                return;
            
            Vector3 local = Quaternion.Inverse(rigidbody.rotation) * velocity;
            float alpha = Mathf.Atan2(-local.y, local.z),
                  beta = Mathf.Atan2(local.x, local.z),
                  density = Mathf.Exp(-rigidbody.position.y / 8500f) * 1.225f,
                  pressure = density * speed * speed * referenceArea * 0.5f,
                  lift = Mathf.Clamp(liftSlope * alpha,
                                     -maximumLiftCoefficient,
                                     maximumLiftCoefficient),
                  drag = inducedDrag * lift * lift + zeroLiftDrag;

            Vector3 direction = velocity / speed,
                    liftAxis = Vector3.ProjectOnPlane(rigidbody.rotation * Vector3.up, direction).normalized,
                    sideAxis = Vector3.ProjectOnPlane(rigidbody.rotation * Vector3.right, direction).normalized,
                    force = liftAxis * (pressure * lift) -
                            direction * (pressure * drag) -
                            sideAxis * (pressure * sideSlope * beta) +
                            rigidbody.rotation * Vector3.forward * Thrust +
                            Physics.gravity * rigidbody.mass;
            
            float weight = rigidbody.mass * Physics.gravity.magnitude,
                  alphaLimit = maximumLiftCoefficient / liftSlope,
                  wantedAlpha = Mathf.Clamp(PitchG * weight / (pressure * liftSlope),
                                            -alphaLimit,
                                            alphaLimit),
                  wantedBeta = Mathf.Clamp(-YawG * weight / (pressure * sideSlope),
                                           -maximumSideslip,
                                           maximumSideslip),
                  pathPitchRate = Vector3.Dot(force, liftAxis) / (rigidbody.mass * speed),
                  pathYawRate = Vector3.Dot(force, sideAxis) / (rigidbody.mass * speed),
                  pitchUp = Mathf.Clamp(response * (wantedAlpha - alpha) + pathPitchRate,
                                        -maximumTurnRate,
                                        maximumTurnRate),
                  yawRight = Mathf.Clamp(pathYawRate - response * (wantedBeta - beta),
                                         -maximumTurnRate,
                                         maximumTurnRate),
                  authority = Mathf.Clamp01(pressure / (fullControlSpeed * fullControlSpeed * referenceArea * 0.5f * 1.225f));

            rigidbody.AddForce(force);
            rigidbody.angularVelocity = rigidbody.rotation * new Vector3(-pitchUp,
                                                                         yawRight,
                                                                         RollRate * authority);
        }
    }
}