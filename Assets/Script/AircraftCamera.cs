using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftCamera : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Camera camera = null;
        internal Camera Camera => camera;
        private Transform _aircraft;
        private readonly Stack<Transform> _ordnance = new();
        private Transform LatestOrdnance => _ordnance.Count > 0 ? _ordnance.Peek() : null;
        private bool IsOrdnanceView { get; set; }

        [Header("Camera"), SerializeField]
        private Vector3 viewOffset = new(0f,
                                         5f,
                                         -32f);
        //m
        [SerializeField] private Vector3 ordnanceViewOffset = new(0f,
                                                                  1.5f,
                                                                  -10f);
        internal bool IsCentered
        {
            get
            {
                const float centeredAngle = 20f;
                return Vector3.Angle(transform.forward, _aircraft.forward) <= centeredAngle;
            }
        }

        private float _fieldOfView, _zoomFieldOfView;

        private Quaternion _heading = Quaternion.identity;
        private readonly CameraOrbit _aircraftOrbit = new(), _ordnanceOrbit = new();
        private CameraOrbit ActiveOrbit => IsOrdnanceView ? _ordnanceOrbit : _aircraftOrbit;
        private bool HasOrdnance => LatestOrdnance != null && LatestOrdnance.gameObject.activeInHierarchy;

        private void Awake()
        {
            _fieldOfView = camera.fieldOfView;

            const float zoomMagnification = 2f;
            _zoomFieldOfView = 2f * Mathf.Atan(Mathf.Tan(_fieldOfView * 0.5f * Mathf.Deg2Rad) / zoomMagnification) * Mathf.Rad2Deg;
        }

        private void LateUpdate()
        {
            if (_aircraft == null)
                return;

            UpdateOrdnanceTarget();

            if (GameInput.OrdnanceView.WasPressedThisFrame())
            {
                if (IsOrdnanceView)
                    IsOrdnanceView = false;
                else if (HasOrdnance)
                    StartOrdnanceView();
            }

            camera.fieldOfView = GameInput.Zoom.IsPressed() ? _zoomFieldOfView : _fieldOfView;
            UpdateOrbit(GameInput.UIInteraction.IsPressed() ? Vector2.zero : GameInput.Look.ReadValue<Vector2>());
        }

        private void UpdateOrbit(Vector2 mouseDelta)
        {

            const float zoomSensitivityScale = 0.5f, sensitivity = 3f;
            float mouseSensitivity = sensitivity * (GameInput.Zoom.IsPressed() ? zoomSensitivityScale : 1f);
            ActiveOrbit.Rotate(mouseDelta * mouseSensitivity);

            SetTransform();
        }

        private void SetTransform()
        {
            Transform target = IsOrdnanceView ? LatestOrdnance : _aircraft;
            CameraOrbit orbit = ActiveOrbit;
            transform.SetPositionAndRotation(target.position + orbit.Offset, orbit.Rotation);
        }

        private Quaternion GetDefaultRotation(Transform target)
        {
            Vector3 forward = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            if (forward.sqrMagnitude > 0.0001f)
                _heading = Quaternion.LookRotation(forward, Vector3.up);

            Vector3 aim = target.forward;
            float pitch = Mathf.Clamp(Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg,
                                      -CameraOrbit.MaximumPitch,
                                      CameraOrbit.MaximumPitch);
            return Quaternion.AngleAxis(-pitch, _heading * Vector3.right) * _heading;
        }

        private void UpdateOrdnanceTarget()
        {
            if (HasOrdnance)
                return;

            while (_ordnance.Count > 0 && !HasOrdnance)
                _ordnance.Pop();

            if (!IsOrdnanceView)
                return;

            if (HasOrdnance)
                StartOrdnanceView();
            else
                IsOrdnanceView = false;
        }

        private void StartOrdnanceView()
        {
            _ordnanceOrbit.Initialize(ordnanceViewOffset, GetDefaultRotation(LatestOrdnance));
            IsOrdnanceView = true;
        }

        internal void SetLatestOrdnance(Transform ordnance)
        {
            _ordnance.Push(ordnance);
            if (IsOrdnanceView && HasOrdnance)
                StartOrdnanceView();
        }

        internal void Initialize(Transform aircraft)
        {
            _aircraft = aircraft;
            _ordnance.Clear();
            IsOrdnanceView = false;
            _aircraftOrbit.Initialize(viewOffset, GetDefaultRotation(aircraft));

            SetTransform();
        }

        internal void SetTarget(Transform aircraft)
        {
            _aircraft = aircraft;
            IsOrdnanceView = false;
            SetTransform();
        }
    }
}