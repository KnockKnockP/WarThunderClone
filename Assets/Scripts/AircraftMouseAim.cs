using UnityEngine;

namespace WarThunderClone
{
    [RequireComponent(typeof(Camera)), DefaultExecutionOrder(10)]
    internal sealed class AircraftMouseAim : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Camera camera;
        [SerializeField] private CursorManager cursorManager;
        [SerializeField] private MouseAimUI uiPrefab;

        [Header("Mouse"), Min(0f), SerializeField] private float sensitivity = 3f;

        private MouseAimUI _ui;
        private Vector3 _aimDirection = Vector3.forward;

        internal Vector3 AimDirection => _aimDirection;
        internal bool IsGuiding => isActiveAndEnabled && cursorManager.State == CursorState.MouseInput;

        private void OnEnable()
        {
            if (_ui != null)
                _ui.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (cursorManager.State != CursorState.MouseInput || Input.GetMouseButton(2))
                return;

            Vector2 mouseDelta = new(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            if (mouseDelta.sqrMagnitude == 0f)
                return;

            float mouseSensitivity = sensitivity * (Input.GetMouseButton(1) ? 0.5f : 1f);
            Quaternion yaw = Quaternion.AngleAxis(mouseDelta.x * mouseSensitivity, Vector3.up), pitch = Quaternion.AngleAxis(-mouseDelta.y * mouseSensitivity, camera.transform.right);
            _aimDirection = (yaw * pitch * _aimDirection).normalized;
        }

        private void LateUpdate()
        {
            Vector3 position = camera.WorldToScreenPoint(camera.transform.position + _aimDirection);
            _ui.SetCursor(position, cursorManager.State == CursorState.MouseInput && position.z > 0f);
        }

        internal void Initialize(Transform aircraft)
        {
            _aimDirection = aircraft.rotation * Vector3.forward;
            _ui = Instantiate(uiPrefab);
        }

        private void OnDisable()
        { 
            if (_ui != null)
                _ui.gameObject.SetActive(false);
        }
    }
}