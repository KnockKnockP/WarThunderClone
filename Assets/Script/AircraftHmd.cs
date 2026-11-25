using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal abstract class AircraftHmd : MonoBehaviour
    {
        [Header("Display"), SerializeField] private Image reticle = null;
        private AircraftCamera _camera;
        protected Image Reticle => reticle;
        protected Camera ViewCamera => _camera.Camera;
        protected Vector3 ViewDirection => _camera.transform.forward;
        protected AircraftScript Aircraft { get; private set; }
        protected virtual bool CanActivate { get; }

        private void LateUpdate()
        {
            bool active = !_camera.IsCentered && CanActivate;
            
            reticle.gameObject.SetActive(active);
            UpdateDisplay(active);
        }

        private void OnDisable()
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