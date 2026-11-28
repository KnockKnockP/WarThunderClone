using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class AcmScanIndicator : MonoBehaviour
    {
        [SerializeField] private Image ring = null;
        private AircraftRadar _radar;
        private Camera _camera;

        internal void SetData(AircraftRadar radar, Camera viewCamera)
        {
            _radar = radar;
            _camera = viewCamera;
            
            bool active = radar.Mode == RadarMode.Acm;
            gameObject.SetActive(active);
            if (!active)
                return;

            if (!TryProject(Vector2.left, out Vector2 left) ||
                !TryProject(Vector2.right, out Vector2 right) ||
                !TryProject(Vector2.down, out Vector2 bottom) ||
                !TryProject(Vector2.up, out Vector2 top))
            {
                ring.enabled = false;
                return;
            }

            ring.enabled = true;
            RectTransform symbol = ring.rectTransform;
            Vector2 horizontal = right - left, vertical = top - bottom;
            
            symbol.anchoredPosition = (left + right + bottom + top) * 0.25f;
            symbol.sizeDelta = new Vector2(horizontal.magnitude, vertical.magnitude);
            symbol.localRotation = Quaternion.Euler(0f,
                                                    0f,
                                                    Mathf.Atan2(horizontal.y, horizontal.x) * Mathf.Rad2Deg);
        }

        private bool TryProject(Vector2 offset, out Vector2 position)
        {
            position = default;
            
            Vector2 angles = _radar.AcmCenter + Vector2.Scale(_radar.AcmAngles * 0.5f, offset);
            Vector3 direction = _radar.ScanRotation * (RadarMath.GetGimbalRotation(angles) * Vector3.forward), screenPoint = _camera.WorldToScreenPoint(_camera.transform.position + direction);
            Canvas canvas = ring.canvas;
            Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return screenPoint.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                                                                                                 screenPoint,
                                                                                                 canvasCamera,
                                                                                                 out position);
        }
    }
}