using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftAiController : MonoBehaviour
    {
        //m (3 nmi)
        private const float TurnRadius = 5556f;
        private const int TurnSegments = 4;

        [Header("Dependencies"), SerializeField] private AircraftScript aircraft = null;
        [SerializeField] private Rigidbody rigidbody = null;

        //m
        [Header("Steering"), Min(1f), SerializeField] private float arrivalRadius = 250f;
        //1/s
        [Min(0.01f), SerializeField] private float steeringResponse = 0.75f;
        //degrees
        [Min(1f), SerializeField] private float fullRollAngle = 45f;
        private Vector3 _destination;
        internal bool HasDestination { get; private set; }
        internal bool HasArrived { get; private set; }
        private Vector3[] _patrolWaypoints;
        private int _patrolWaypointIndex;

        private void FixedUpdate()
        {
            if (!HasDestination)
                return;

            Vector3 toDestination = _destination - rigidbody.position;
            if (toDestination.sqrMagnitude <= arrivalRadius * arrivalRadius)
            {
                if (_patrolWaypoints == null)
                {
                    ClearDestination();
                    HasArrived = true;
                    return;
                }

                _patrolWaypointIndex = (_patrolWaypointIndex + 1) % _patrolWaypoints.Length;
                _destination = _patrolWaypoints[_patrolWaypointIndex];
                toDestination = _destination - rigidbody.position;
            }

            Quaternion rotation = rigidbody.rotation;
            Vector3 velocity = rigidbody.linearVelocity;
            float speed = velocity.magnitude;
            Vector3 forward = speed > 1f ? velocity / speed : rotation * Vector3.forward,
                    up = Vector3.ProjectOnPlane(rotation * Vector3.up, forward).normalized,
                    direction = toDestination.normalized,
                    turn = Vector3.ProjectOnPlane(direction, forward);
            if (turn.sqrMagnitude < 0.0001f && Vector3.Dot(forward, direction) < 0f)
                turn = Vector3.ProjectOnPlane(rotation * Vector3.right, forward);

            float angle = Vector3.Angle(forward, direction) * Mathf.Deg2Rad;
            Vector3 lift = turn.normalized * (angle * speed * steeringResponse) - Vector3.ProjectOnPlane(Physics.gravity, forward),
                    desiredUp = lift.sqrMagnitude > 0.0001f ? lift.normalized : up;
            float bankError = Vector3.SignedAngle(up,
                                                  desiredUp,
                                                  forward),
                  load = Mathf.Max(0f, Vector3.Dot(lift, up)) / Physics.gravity.magnitude,
                  pitch = load >= 1f ? -(load - 1f) / (aircraft.MaximumG - 1f) : (1f - load) / (1f - aircraft.MinimumG);

            aircraft.Controls.Stick = new Vector3(Mathf.Clamp(pitch,
                                                              -1f,
                                                              1f),
                                                  0f,
                                                  Mathf.Clamp(bankError / fullRollAngle,
                                                              -1f,
                                                              1f));
            aircraft.Controls.SetThrottle(1f);
        }

        private void OnDisable() => ClearDestination();

        internal void StartRacetrack(float legLength)
        {
            Vector3 start = rigidbody.position,
                    end = start + rigidbody.rotation * Vector3.forward * legLength,
                    turnOffset = rigidbody.rotation * Vector3.right * TurnRadius,
                    outboundTurnCenter = end + turnOffset,
                    inboundTurnCenter = start + turnOffset;

            SetDestination(end);
            _patrolWaypoints = new Vector3[2 * (TurnSegments + 1)];
            _patrolWaypointIndex = 0;
            _patrolWaypoints[0] = end;
            _patrolWaypoints[TurnSegments + 1] = start + 2f * turnOffset;

            for (int i = 1; i <= TurnSegments; i++)
            {
                Vector3 radius = Quaternion.AngleAxis(180f * i / TurnSegments, Vector3.up) * turnOffset;
                _patrolWaypoints[i] = outboundTurnCenter - radius;
                _patrolWaypoints[TurnSegments + 1 + i] = inboundTurnCenter + radius;
            }
        }

        internal void SetDestination(Vector3 position)
        {
            _patrolWaypoints = null;
            _destination = position;
            HasDestination = true;
            HasArrived = false;
        }

        internal void ClearDestination()
        {
            _patrolWaypoints = null;
            HasDestination = false;
            HasArrived = false;
            aircraft.Controls.Stick = Vector3.zero;
        }
    }
}