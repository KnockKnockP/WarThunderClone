using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RadarDisplay : MonoBehaviour
    {
        //m
        private const float DisplayRange = 200000f;
        //Canvas units
        private const float BorderPadding = 2f;

        [Header("Dependencies"), SerializeField] private RectTransform bScope = null;
        [SerializeField] private RectTransform scanZone = null;
        [SerializeField] private RectTransform radarBrickPrefab = null;
        private Radar _radar;
        private readonly List<RectTransform> _radarBricks = new();

        private void LateUpdate()
        {
            UpdateScanAzimuth();
            
            int visible = 0;
            foreach (RadarReturn radarReturn in _radar.Returns)
                if (TryGetReturnPosition(radarReturn, out Vector2 position))
                {
                    RectTransform marker = GetReturnMarker(visible++);
                    marker.anchoredPosition = position;
                }

            HideReturns(visible);
        }

        private void OnDisable() => HideReturns(0);

        internal void Initialize(AircraftScript aircraft)
        {
            _radar = aircraft.GetComponentInChildren<Radar>();
            
            HideReturns(0);
            UpdateScanAzimuth();
        }

        private void UpdateScanAzimuth()
        {
            Rect area = GetPlotArea();
            float angleScale = area.width / _radar.AzimuthFieldOfRegard;
            
            scanZone.sizeDelta = new Vector2(_radar.BeamWidth * angleScale, 0f);
            scanZone.anchoredPosition = new Vector2(_radar.AntennaAzimuth * angleScale, 0f);
        }

        private Rect GetPlotArea()
        {
            Rect area = bScope.rect;
            area.xMin += BorderPadding;
            area.xMax -= BorderPadding;
            area.yMin += BorderPadding;
            area.yMax -= BorderPadding;
            return area;
        }

        private bool TryGetReturnPosition(RadarReturn measurement, out Vector2 position)
        {
            position = Vector2.zero;
            if (measurement.Range < 0f || measurement.Range > DisplayRange)
                return false;

            Vector3 direction = Quaternion.Inverse(_radar.MountRotation) * measurement.Direction;
            float azimuth = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(azimuth) > _radar.AzimuthFieldOfRegard * 0.5f)
                return false;

            Rect area = GetPlotArea();
            float halfHeight = radarBrickPrefab.rect.height * 0.5f;
            position = new Vector2(Mathf.Lerp(area.xMin,
                                              area.xMax,
                                              azimuth / _radar.AzimuthFieldOfRegard + 0.5f),
                                   Mathf.Lerp(area.yMin + halfHeight,
                                              area.yMax - halfHeight,
                                              measurement.Range / DisplayRange));
            return true;
        }

        private RectTransform GetReturnMarker(int index)
        {
            if (index == _radarBricks.Count)
                _radarBricks.Add(Instantiate(radarBrickPrefab, radarBrickPrefab.parent));

            RectTransform marker = _radarBricks[index];
            marker.gameObject.SetActive(true);
            return marker;
        }

        private void HideReturns(int first)
        {
            for (int i = first; i < _radarBricks.Count; i++)
                _radarBricks[i].gameObject.SetActive(false);
        }
    }
}