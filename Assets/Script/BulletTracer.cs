using UnityEngine;

namespace WarThunderClone
{
    internal sealed class BulletTracer : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;
        [SerializeField] private LineRenderer core = null, glow = null;

        [Header("Streak"), Min(0.1f), SerializeField] private float maxLength = 4f;
        [Min(0.001f), SerializeField] private float exposureTime = 0.004f;
        [Range(0f, 1f), SerializeField] private float coreLengthRatio = 0.75f;

        private Vector3 _previousPosition;
        private float _distanceTravelled;

        //AI
        private static void SetStreak(LineRenderer line,
                                      Vector3 head,
                                      Vector3 direction,
                                      float length)
        {
            for (int i = 0; i < line.positionCount; i++)
                line.SetPosition(i, head - direction * (length * (1f - i / (float)(line.positionCount - 1))));
        }

        private void Awake()
        {
            _previousPosition = transform.position;
            SetStreak(core,
                      _previousPosition,
                      transform.forward,
                      0f);
            SetStreak(glow,
                      _previousPosition,
                      transform.forward,
                      0f);
        }

        //AI
        private void LateUpdate()
        {
            Vector3 position = transform.position;
            _distanceTravelled += Vector3.Distance(position, _previousPosition);
            _previousPosition = position;

            Vector3 velocity = rigidbody.linearVelocity;
            float speed = velocity.magnitude;
            Vector3 direction = speed > 0.01f ? velocity / speed : transform.forward;
 
            float length = Mathf.Min(maxLength, Mathf.Min(speed * exposureTime, _distanceTravelled + core.widthMultiplier));
            SetStreak(glow,
                      position,
                      direction,
                      length);
            SetStreak(core,
                      position,
                      direction,
                      length * coreLengthRatio);
        }
    }
}