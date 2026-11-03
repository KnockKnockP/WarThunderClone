using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftCamera : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Camera camera;
        [SerializeField] private CursorManager cursorManager;
        [SerializeField] private AircraftMouseAim mouseAim;

        [Header("Camera"), SerializeField]
        private Vector3 viewOffset = new(0f, 5f, -32f);
        [Min(0f), SerializeField] private float sensitivity = 3f;

        private Transform _aircraft;
        private float _fieldOfView, _zoomFieldOfView;
        
        private Vector3 _offset, _referenceOffset;
        private Quaternion _rotation,
                           _referenceRotation,
                           _heading = Quaternion.identity;
        
        private float _yaw,
                      _pitch,
                      _returnProgress,
                      _returnVelocity;
        private bool _isReturning;
        
        internal bool IsInFreeLook => cursorManager.State == CursorState.FreeLook;
        
        private Vector3 DefaultOffset => DefaultRotation * viewOffset;
        private Quaternion DefaultRotation
        {
            get
            {
                Vector3 forward = Vector3.ProjectOnPlane(_aircraft.forward, Vector3.up);
                if (forward.sqrMagnitude > 0.0001f)
                    _heading = Quaternion.LookRotation(forward, Vector3.up);

                Vector3 aim = mouseAim != null && mouseAim.IsGuiding ? mouseAim.AimDirection : _aircraft.forward;
                float pitch = Mathf.Clamp(Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg,
                                          -MaximumPitch,
                                          MaximumPitch);
                return Quaternion.AngleAxis(-pitch, _heading * Vector3.right) * _heading;
            }
        }
        
        private const float MaximumPitch = 89f, SmoothTime = 0.1f;

        private void Awake()
        {
            _fieldOfView = camera.fieldOfView;
            _zoomFieldOfView = 2f * Mathf.Atan(Mathf.Tan(_fieldOfView * 0.5f * Mathf.Deg2Rad) / 2f) * Mathf.Rad2Deg;
        }

        internal void Initialize(Transform aircraft)
        {
            _aircraft = aircraft;
            _offset = DefaultOffset;
            _rotation = DefaultRotation;
            
            SetTransform();
        }

        private void LateUpdate()
        {
            camera.fieldOfView = Input.GetMouseButton(1) ? _zoomFieldOfView : _fieldOfView;

            bool shouldFreeLook = Input.GetMouseButtonDown(2);
            if (shouldFreeLook)
                StartFreeLook();
            
            if (IsInFreeLook && !Input.GetMouseButton(2))
                StopFreelook();
            
            UpdateOrbit(IsInFreeLook && !shouldFreeLook ? new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) : Vector2.zero);
        }

        private void StartFreeLook()
        {
            if (IsInFreeLook)
                return;

            cursorManager.State = CursorState.FreeLook;
            _isReturning = false;
            _yaw = _pitch = 0f;
            _referenceOffset = _offset;
            _referenceRotation = _rotation;
        }

        private void StopFreelook()
        {
            if (!IsInFreeLook)
                return;

            cursorManager.State = CursorState.MouseInput;
            _isReturning = true;
            _returnProgress = 0f;
            _referenceOffset = _offset;
            _referenceRotation = _rotation;
        }

        private void UpdateOrbit(Vector2 mouseDelta)
        {
            if (IsInFreeLook)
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
            }
            else
            {
                Vector3 targetOffset = DefaultOffset;
                if (_isReturning)
                {
                    _returnProgress = Mathf.SmoothDamp(_returnProgress,
                                                       1f,
                                                       ref _returnVelocity,
                                                       SmoothTime,
                                                       Mathf.Infinity,
                                                       Time.unscaledDeltaTime);
                    _offset = Vector3.Slerp(_referenceOffset,
                                            targetOffset,
                                            _returnProgress);
                    _rotation = Quaternion.Slerp(_referenceRotation,
                                                 DefaultRotation,
                                                 _returnProgress);

                    if (_returnProgress >= 0.99f)
                        _isReturning = false;
                }

                if (!_isReturning)
                {
                    _offset = targetOffset;
                    _rotation = DefaultRotation;
                }
            }

            SetTransform();
        }

        private void SetTransform() => transform.SetPositionAndRotation(_aircraft.position + _offset, _rotation);
    }
}