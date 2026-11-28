using UnityEngine;

namespace WarThunderClone
{
    internal abstract class AircraftHmd : MonoBehaviour
    {
        [Header("Display"), SerializeField] private RectTransform display = null;
        private AircraftCamera _camera;
        protected RectTransform Display => display;
        protected Camera ViewCamera => _camera.Camera;
        protected Vector3 ViewDirection => _camera.transform.forward;
        protected AircraftScript Aircraft { get; private set; }
        protected virtual bool CanActivate { get; }
        internal bool IsVisible => isActiveAndEnabled &&
                                   !_camera.IsCentered &&
                                   CanActivate;
        internal Vector3 AimDirection => ViewDirection;

        private void LateUpdate()
        {
            bool active = IsVisible;
            display.gameObject.SetActive(active);
            UpdateDisplay(active);
        }

        private void OnDisable()
        {
            display.gameObject.SetActive(false);
            UpdateDisplay(false);
        }

        internal void Initialize(AircraftScript aircraft)
        {
            Aircraft = aircraft;
            _camera = FindAnyObjectByType<AircraftCamera>();
        }

        protected abstract void UpdateDisplay(bool active);
    }
}