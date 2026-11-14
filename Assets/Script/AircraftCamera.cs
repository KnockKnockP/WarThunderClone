using UnityEngine;

namespace WarThunderClone
{
    [DefaultExecutionOrder(-100)]
    internal sealed class AircraftCamera : MonoBehaviour
    {
        private const float MaximumPitch = 89f;

        [Header("Dependencies"), SerializeField] private Camera camera = null;
        private Transform _aircraft;

        [Header("Camera"), SerializeField]
        private Vector3 viewOffset = new(0f,
                                         5f,
                                         -32f);
        [Min(0f), SerializeField] private float sensitivity = 3f;
        //degrees
        [Min(0f), SerializeField] private float centeredAngle = 20f;
        internal bool IsCentered => Vector3.Angle(transform.forward, _aircraft.forward) <= centeredAngle;

        private float _fieldOfView, _zoomFieldOfView;

        private Vector3 _offset, _referenceOffset;
        private Quaternion _rotation,
                           _referenceRotation,
                           _heading = Quaternion.identity;
        private float _yaw, _pitch;
        private Vector3 DefaultOffset => DefaultRotation * viewOffset;
        private Quaternion DefaultRotation
        {
            get
            {
                Vector3 forward = Vector3.ProjectOnPlane(_aircraft.forward, Vector3.up);
                if (forward.sqrMagnitude > 0.0001f)
                    _heading = Quaternion.LookRotation(forward, Vector3.up);

                Vector3 aim = _aircraft.forward;
                float pitch = Mathf.Clamp(Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg,
                                          -MaximumPitch,
                                          MaximumPitch);
                return Quaternion.AngleAxis(-pitch, _heading * Vector3.right) * _heading;
            }
        }

        private void Awake()
        {
            _fieldOfView = camera.fieldOfView;
            _zoomFieldOfView = 2f * Mathf.Atan(Mathf.Tan(_fieldOfView * 0.5f * Mathf.Deg2Rad) / 2f) * Mathf.Rad2Deg;
        }

        private void LateUpdate()
        {
            camera.fieldOfView = Input.GetMouseButton(1) ? _zoomFieldOfView : _fieldOfView;

            UpdateOrbit(Input.GetKey(KeyCode.LeftAlt) ? Vector2.zero : new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")));
        }

        private void UpdateOrbit(Vector2 mouseDelta)
        {
            float mouseSensitivity = sensitivity * (Input.GetMouseButton(1) ? 0.5f : 1f);
            _yaw += mouseDelta.x * mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - mouseDelta.y * mouseSensitivity,
                                 -MaximumPitch,
                                 MaximumPitch);

            Quaternion yaw = Quaternion.AngleAxis(_yaw, Vector3.up),
                       pitch = Quaternion.AngleAxis(_pitch, yaw * (_referenceRotation * Vector3.right)),
                       orbit = pitch * yaw;
            _offset = orbit * _referenceOffset;
            _rotation = orbit * _referenceRotation;

            SetTransform();
        }

        private void SetTransform() => transform.SetPositionAndRotation(_aircraft.position + _offset, _rotation);

        internal void Initialize(Transform aircraft)
        {
            _aircraft = aircraft;
            _offset = DefaultOffset;
            _rotation = DefaultRotation;
            _referenceOffset = _offset;
            _referenceRotation = _rotation;

            SetTransform();
        }

        internal void SetTarget(Transform aircraft)
        {
            _aircraft = aircraft;
            SetTransform();
        }
    }
}