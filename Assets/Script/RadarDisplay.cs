using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class RadarDisplay : MonoBehaviour
    {
        //m
        private const float DisplayRange = 200000f;

        [Header("Dependencies"), SerializeField] private RectTransform bScope = null;
        [SerializeField] private RectTransform scanZone = null;
        [SerializeField] private RectTransform radarBrickPrefab = null;
        [SerializeField] private TMP_Text scanRangeText = null;
        private Radar _radar;
        private readonly List<RectTransform> _radarBricks = new();
        private readonly List<RadarReturn> _displayReturns = new();
        private Vector2 _displayScanCenter;
        private int _displayScanIndex = -1;

        private void Update()
        {
            float horizontal = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f),
                  vertical = (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            Vector2 input = new(horizontal, vertical);
            
            if (input != Vector2.zero)
                _radar.MoveScanCenter(Vector2.ClampMagnitude(input, 1f) * (Time.deltaTime * 40f));
        }

        private void LateUpdate()
        {
            UpdateScanZone();
            UpdateControls();
            UpdateReturns();
            
            int visible = 0;
            foreach (RadarReturn radarReturn in _displayReturns)
                if (TryGetBirckPosition(radarReturn, out Vector2 position))
                {
                    RectTransform brick = GetBrick(visible++);
                    brick.anchoredPosition = position;
                }

            HideBricks(visible);
        }

        private void OnDisable()
        {
            _displayReturns.Clear();
            HideBricks(0);
        }

        internal void Initialize(AircraftScript aircraft)
        {
            _radar = aircraft.GetComponentInChildren<Radar>();
            _displayReturns.Clear();
            
            HideBricks(0);
            UpdateScanZone();
            UpdateControls();
        }

        public void CycleScanZone() => _radar.CycleScanZone();

        public void CenterScan() => _radar.CenterScan();

        private void UpdateControls()
        {
            Vector2 range = _radar.ScanZone;
            scanRangeText.text = $"{range.x:0.#}° × {range.y:0.#}°";
        }

        private void UpdateScanZone()
        {
            Rect area = bScope.rect;
            float angleScale = area.width / _radar.FoR;
            
            scanZone.sizeDelta = new Vector2(_radar.ScanZone.x * angleScale, 0f);
            scanZone.anchoredPosition = new Vector2(_radar.ScanCenter.x * angleScale, 0f);
        }

        private void UpdateReturns()
        {
            if (_displayScanIndex != _radar.ScanRangeIndex || _displayScanCenter != _radar.ScanCenter)
                _displayReturns.Clear();

            _displayScanIndex = _radar.ScanRangeIndex;
            _displayScanCenter = _radar.ScanCenter;

            double maximumAge = _radar.ScanCycleDuration + 1d;
            for (int i = _displayReturns.Count - 1; i >= 0; i--)
                if (Time.timeAsDouble - _displayReturns[i].Timestamp > maximumAge)
                    _displayReturns.RemoveAt(i);

            //foreach (RadarReturn radarReturn in _radar.Returns)
            //    if (Time.timeAsDouble - radarReturn.Timestamp <= maximumAge && TryGetReturnPosition(radarReturn, out Vector2 position))
            //        StoreReturn(radarReturn, position);
            foreach (RadarReturn radarReturn in _radar.Returns)
                if (TryGetBirckPosition(radarReturn, out Vector2 _))
                    _displayReturns.Add(radarReturn);
        }

        private bool TryGetBirckPosition(RadarReturn measurement, out Vector2 position)
        {
            position = Vector2.zero;
            if (measurement.Range is < 0f or > DisplayRange)
                return false;

            Vector3 direction = Quaternion.Inverse(_radar.MountRotation) * measurement.Direction;
            float azimuth = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(azimuth) > _radar.FoR * 0.5f)
                return false;
            
            Rect area = bScope.rect;
            float halfHeight = radarBrickPrefab.rect.height * 0.5f;
            position = new Vector2(Mathf.Lerp(area.xMin,
                                              area.xMax,
                                              azimuth / _radar.FoR + 0.5f),
                                   Mathf.Lerp(area.yMin + halfHeight,
                                              area.yMax - halfHeight,
                                              measurement.Range / DisplayRange));
            return true;
        }

        private RectTransform GetBrick(int index)
        {
            if (index == _radarBricks.Count)
                _radarBricks.Add(Instantiate(radarBrickPrefab, radarBrickPrefab.parent));

            RectTransform radarBrick = _radarBricks[index];
            radarBrick.gameObject.SetActive(true);
            return radarBrick;
        }

        private void HideBricks(int first)
        {
            for (int i = first; i < _radarBricks.Count; i++)
                _radarBricks[i].gameObject.SetActive(false);
        }
    }
}