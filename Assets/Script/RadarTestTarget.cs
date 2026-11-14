using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RadarTestTarget : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;

        //m/s
        [Header("Movement"), SerializeField] private Vector2 speedRange = new(150f, 300f);
        //s
        [SerializeField] private Vector2 courseInterval = new(10f, 25f);
        private double _nextCourseTime;

        private void Start() => ChangeCourse();

        private void FixedUpdate()
        {
            if (Time.fixedTimeAsDouble >= _nextCourseTime)
                ChangeCourse();
        }

        private void ChangeCourse()
        {
            rigidbody.rotation = Quaternion.Euler(0f,
                                                  Random.Range(0f, 360f),
                                                  0f);
            rigidbody.linearVelocity = rigidbody.rotation * Vector3.forward * Random.Range(speedRange.x, speedRange.y);
            _nextCourseTime = Time.fixedTimeAsDouble + Random.Range(courseInterval.x, courseInterval.y);
        }
    }
}