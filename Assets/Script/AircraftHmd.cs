using UnityEngine;

namespace WarThunderClone
{
    internal abstract class AircraftHmd : MonoBehaviour
    {
        [Header("Display"), SerializeField] private RectTransform display = null;
        private AircraftCamera _camera;
        protected IrMissile SlavedMissile { get; private set; }
        protected RectTransform Display => display;
        protected Camera ViewCamera => _camera.Camera;
        private Vector3 ViewDirection => _camera.transform.forward;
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
            UpdateSeekerCue(active);
            UpdateDisplay(active);
        }

        private void OnDisable()
        {
            display.gameObject.SetActive(false);
            UpdateSeekerCue(false);
            UpdateDisplay(false);
        }

        internal virtual void Initialize(AircraftScript aircraft)
        {
            Aircraft = aircraft;
            _camera = FindAnyObjectByType<AircraftCamera>();
        }

        protected abstract void UpdateDisplay(bool active);

        private void UpdateSeekerCue(bool active)
        {
            IrMissile missile = active ? Aircraft.GetNextWeapon() as IrMissile : null;
            if (SlavedMissile != missile)
            {
                if (SlavedMissile != null)
                    SlavedMissile.SlavedDirection = null;

                SlavedMissile = missile;
            }

            if (SlavedMissile != null)
                SlavedMissile.SlavedDirection = ViewDirection;
        }
    }
}