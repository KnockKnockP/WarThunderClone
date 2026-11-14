using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal abstract class AircraftHmd : MonoBehaviour
    {
        [Header("Display"), SerializeField] private Image reticle;
        private AircraftCamera _camera;
        protected Image Reticle => reticle;
        protected Vector3 ViewDirection => _camera.transform.forward;
        protected AircraftScript Aircraft { get; private set; }
        protected abstract bool CanActivate { get; }

        protected void LateUpdate()
        {
            bool active = !_camera.IsCentered && CanActivate;
            reticle.gameObject.SetActive(active);
            UpdateDisplay(active);
        }

        protected void OnDisable()
        {
            reticle.gameObject.SetActive(false);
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