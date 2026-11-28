using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class AcmScanIndicator : MaskableGraphic
    {
        private const int Segments = 64;

        [SerializeField] private float thickness = 1.5f;
        private AircraftRadar _radar;
        private Camera _camera;

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            for (int i = 0; i < Segments; i++)
            {
                if (!TryProject(i, out Vector2 start) || !TryProject(i + 1, out Vector2 end))
                    continue;

                Vector2 direction = end - start, normal = new Vector2(-direction.y, direction.x).normalized * (thickness * 0.5f);
                int first = vertices.currentVertCount;
                vertices.AddVert(start + normal,
                                 color,
                                 Vector2.zero);
                vertices.AddVert(end + normal,
                                 color,
                                 Vector2.zero);
                vertices.AddVert(end - normal,
                                 color,
                                 Vector2.zero);
                vertices.AddVert(start - normal,
                                 color,
                                 Vector2.zero);
                vertices.AddTriangle(first,
                                     first + 1,
                                     first + 2);
                vertices.AddTriangle(first,
                                     first + 2,
                                     first + 3);
            }
        }

        internal void SetData(AircraftRadar radar, Camera viewCamera)
        {
            _radar = radar;
            _camera = viewCamera;
            bool visible = radar.Mode == RadarMode.Acm;
            gameObject.SetActive(visible);
            if (visible)
                SetVerticesDirty();
        }

        private bool TryProject(int point, out Vector2 position)
        {
            float angle = point * (Mathf.PI * 2f / Segments);
            // Full scan angles are in degrees, in the radar's stabilized scan frame.
            Vector2 offset = Vector2.Scale(_radar.AcmAngles * 0.5f, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
            Vector3 direction = _radar.ScanRotation * (RadarMath.GetGimbalRotation(_radar.AcmCenter + offset) * Vector3.forward), screenPoint = _camera.WorldToScreenPoint(_camera.transform.position + direction);
            Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            position = default;
            return screenPoint.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,
                                                                                                 screenPoint,
                                                                                                 canvasCamera,
                                                                                                 out position);
        }
    }
}