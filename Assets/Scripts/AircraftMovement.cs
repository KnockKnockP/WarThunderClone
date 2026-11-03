using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftMovement : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody;
        [SerializeField] private AircraftInput aircraftInput;

        //degrees/s
        [Header("Steering"), Min(1f), SerializeField] private float turnRate = 60f;
        [Min(1f), SerializeField] private float rollRate = 240f;
        [Min(1f), SerializeField] private float maximumG = 9f;
        [Min(1f), SerializeField] private float cornerSpeed = 180f;

        [Header("Energy"), Min(0f), SerializeField] private float acceleration = 12f;
        [Min(0f), SerializeField] private float drag = 0.00006f, turnDrag = 0.2f;

        internal float Throttle => aircraftInput.Throttle;
        internal Vector3 Input_ { get; private set; }

        internal void Simulate()
        {
            float dt = Time.fixedDeltaTime,
                  speed = rigidbody.linearVelocity.magnitude,
                  speedScale = speed * speed / (cornerSpeed * cornerSpeed);

            Vector3 forward = rigidbody.rotation * Vector3.forward,
                    velocity = rigidbody.linearVelocity,
                    direction = speed > 0.01f ? velocity / speed : forward,
                    steering = rigidbody.rotation * GetSteering(forward),
                    target = Quaternion.AngleAxis(steering.magnitude * dt * Mathf.Rad2Deg, steering.normalized) * forward,
                    requested = Vector3.ProjectOnPlane((target * speed - velocity) / dt - Physics.gravity, direction),
                    normal = Vector3.ClampMagnitude(requested, maximumG * 9.81f * Mathf.Clamp01(speedScale));

            float loadG = normal.magnitude / 9.81f,
                  resistance = drag * speed * speed + turnDrag * loadG * loadG / Mathf.Max(0.1f, speedScale);

            Vector3 totalAcceleration = normal + Physics.gravity + direction * (Throttle * acceleration - resistance), nextVelocity = velocity + totalAcceleration * dt;

            if (speed > 1f)
                nextVelocity = nextVelocity.normalized * Mathf.Max(0f, speed + Vector3.Dot(totalAcceleration, direction) * dt);
            rigidbody.AddForce((nextVelocity - velocity) / dt, ForceMode.Acceleration);

            Vector3 nextDirection = nextVelocity.sqrMagnitude > 0.0001f ? nextVelocity.normalized : forward,
                    turn = GetTurnVelocity(forward, nextDirection),
                    localTurn = Quaternion.Inverse(rigidbody.rotation) * turn;
            rigidbody.angularVelocity = turn + rigidbody.rotation * Vector3.forward * (aircraftInput.KeyboardInput_.z * rollRate * Mathf.Deg2Rad);
            Input_ = new Vector3(Mathf.Clamp(localTurn.x * Mathf.Rad2Deg / turnRate,
                                             -1f,
                                             1f),
                                 Mathf.Clamp(localTurn.y * Mathf.Rad2Deg / turnRate,
                                             -1f,
                                             1f),
                                 aircraftInput.KeyboardInput_.z);
        }

        private Vector3 GetSteering(Vector3 forward)
        {
            Vector3 keyboard = aircraftInput.KeyboardInput_, rates = Vector3.zero;
            if (aircraftInput.MouseAim.IsGuiding)
                rates = Quaternion.Inverse(rigidbody.rotation) * GetTurnVelocity(forward, aircraftInput.MouseAim.AimDirection);

            if (Mathf.Abs(keyboard.x) > 0.001f)
                rates.x = keyboard.x * turnRate * Mathf.Deg2Rad;

            if (Mathf.Abs(keyboard.y) > 0.001f)
                rates.y = keyboard.y * turnRate * Mathf.Deg2Rad;

            return Vector3.ClampMagnitude(rates, turnRate * Mathf.Deg2Rad);
        }

        private Vector3 GetTurnVelocity(Vector3 from, Vector3 to)
        {
            Vector3 axis = Vector3.Cross(from, to);
            float dot = Vector3.Dot(from, to), angle = Mathf.Atan2(axis.magnitude, dot);

            if (axis.sqrMagnitude < 0.0000000001f && dot < 0f)
                axis = rigidbody.rotation * Vector3.up;

            return axis / Mathf.Max(0.00000001f, axis.magnitude) * (angle / Time.fixedDeltaTime);
        }
    }
}