using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AeroBody : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;

        //m^2
        [Header("Aerodynamics"), Min(0f), SerializeField] private float referenceArea = 52.5f;
        [Min(0f), SerializeField] private float liftSlope = 5.76f,
                                                sideSlope = 0.86f,
        //Per radian
                                                maximumLiftCoefficient = 1.83f,
                                                zeroLiftDrag = 0.025f,
                                                inducedDrag = 0.076f;
        [SerializeField] private AnimationCurve dragRise = new(new Keyframe(0f, 1f),
                                                               new Keyframe(0.85f, 1f),
                                                               new Keyframe(1f, 1.45f),
                                                               new Keyframe(1.2f, 1.72f),
                                                               new Keyframe(1.5f, 1.38f),
                                                               new Keyframe(1.7f, 1.2f),
                                                               new Keyframe(2f, 1.1f),
                                                               new Keyframe(2.4f, 1.05f));
        private float DensityRatio => Atmosphere.GetDensityRatio(rigidbody.position.y);

        [Header("Control"), Min(0f), SerializeField] private float response = 4f;
        //radians
        [Min(0f), SerializeField] private float maximumTurnRate = 1.05f, maximumSideslip = 0.175f;
        //m/s
        [Min(1f), SerializeField] private float fullControlSpeed = 150f;
        internal float PitchG { private get; set; } = 1f;
        internal float YawG { private get; set; }
        internal float RollRate { private get; set; }

        [Min(0f), SerializeField] private float maximumG = 7.5f,
                                                maximumYawG = 1f,
        //degrees/s
                                                rollRate = 200f;
        [Header("Limits"), SerializeField] private float minimumG = -3f;
        internal float MinimumG => minimumG;
        internal float MaximumG => maximumG;
        internal float MaximumYawG => maximumYawG;
        //radians/s
        internal float MaximumRollRate => rollRate * Mathf.Deg2Rad;

        //N
        [Header("Propulsion"), Min(0f), SerializeField] private float maximumThrust = 238000f;
        [Min(0f), SerializeField] private float thrustLapse = 0.7f;
        internal float Throttle { private get; set; }

        internal Vector3 Velocity => rigidbody.linearVelocity;
        internal float Mach => Atmosphere.GetMachNumber(Velocity.magnitude, rigidbody.position.y);

        //AI
        internal void Simulate(float externalThrust = 0f)
        {
            float densityRatio = DensityRatio;
            Vector3 baseForce = (GetThrustAcceleration(externalThrust, densityRatio) + Physics.gravity) * rigidbody.mass, velocity = rigidbody.linearVelocity;
            float speed = velocity.magnitude;
            if (speed < 1f)
            {
                rigidbody.AddForce(baseForce);
                return;
            }

            Vector3 local = Quaternion.Inverse(rigidbody.rotation) * velocity;

            const float seaLevelAirDensity = 1.225f;
            float alpha = Mathf.Atan2(-local.y, local.z),
                  beta = Mathf.Atan2(local.x, local.z),
                  density = densityRatio * seaLevelAirDensity,
                  forceScale = density * speed * speed * referenceArea * 0.5f,
                  lift = Mathf.Clamp(liftSlope * alpha,
                                     -maximumLiftCoefficient,
                                     maximumLiftCoefficient),
                  side = sideSlope * beta,
                  drag = inducedDrag * (lift * lift + side * side) + zeroLiftDrag * dragRise.Evaluate(Mach);

            Vector3 direction = velocity / speed,
                    liftAxis = Vector3.ProjectOnPlane(rigidbody.rotation * Vector3.up, direction).normalized,
                    sideAxis = Vector3.ProjectOnPlane(rigidbody.rotation * Vector3.right, direction).normalized,
                    force = liftAxis * (forceScale * lift)
                            - direction * (forceScale * drag)
                            - sideAxis * (forceScale * side)
                            + baseForce;

            float weight = rigidbody.mass * Physics.gravity.magnitude,
                  alphaLimit = maximumLiftCoefficient / liftSlope,
                  pitchG = Mathf.Clamp(PitchG,
                                       minimumG,
                                       maximumG),
                  yawG = Mathf.Clamp(YawG,
                                     -maximumYawG,
                                     maximumYawG),
                  roll = Mathf.Clamp(RollRate,
                                     -MaximumRollRate,
                                     MaximumRollRate),
                  wantedAlpha = Mathf.Clamp(pitchG * weight / (forceScale * liftSlope),
                                            -alphaLimit,
                                            alphaLimit),
                  wantedBeta = Mathf.Clamp(-yawG * weight / (forceScale * sideSlope),
                                           -maximumSideslip,
                                           maximumSideslip),
                  pathPitchRate = Vector3.Dot(force, liftAxis) / (rigidbody.mass * speed),
                  pathYawRate = Vector3.Dot(force, sideAxis) / (rigidbody.mass * speed),
                  authority = Mathf.Clamp01(densityRatio * speed * speed / (fullControlSpeed * fullControlSpeed)),
                  turnRateLimit = maximumTurnRate * authority,
                  pitchUp = Mathf.Clamp(response * (wantedAlpha - alpha) + pathPitchRate,
                                        -turnRateLimit,
                                        turnRateLimit),
                  yawRight = Mathf.Clamp(pathYawRate - response * (wantedBeta - beta),
                                         -turnRateLimit,
                                         turnRateLimit);

            rigidbody.AddForce(force);
            rigidbody.angularVelocity = rigidbody.rotation * new Vector3(-pitchUp,
                                                                         yawRight,
                                                                         roll * authority);
        }

        internal Vector3 GetThrustAcceleration(float externalThrust) => GetThrustAcceleration(externalThrust, DensityRatio);

        private Vector3 GetThrustAcceleration(float externalThrust, float densityRatio)
        {
            float thrust = Throttle * maximumThrust * Mathf.Pow(densityRatio, thrustLapse) + externalThrust;
            return rigidbody.rotation * Vector3.forward * (thrust / rigidbody.mass);
        }
    }
}