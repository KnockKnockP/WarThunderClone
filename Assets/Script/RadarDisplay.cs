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
        [SerializeField] private Button lockButton = null;
        [SerializeField] private TMP_Text lockText = null;
        private Radar _radar;
        private readonly List<RadarBlip> _blips = new();
        private readonly Stack<RectTransform> _unusedBricks = new();
        //s
        private double _lastReturnTime = double.NegativeInfinity;
        private Vector2 _displayScanCenter;
        private int _displayScanIndex = -1;
        private RadarBlip? _selectedBlip;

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
            UpdateBlips();
            UpdateControls();
        }

        private void OnDisable()
        {
            ClearBlips();
            _lastReturnTime = double.NegativeInfinity;
        }

        internal void Initialize(AircraftScript aircraft)
        {
            _radar = aircraft.GetComponentInChildren<Radar>();
            ClearBlips();
            _lastReturnTime = double.NegativeInfinity;
            
            UpdateScanZone();
            UpdateControls();
        }

        public void CycleScanZone() => _radar.CycleScanZone();

        public void CenterScan() => _radar.CenterScan();

        internal void SelectBrick(RectTransform brick)
        {
            if (_radar.Mode != RadarMode.Ltws)
                return;
            
            foreach (RadarBlip blip in _blips)
                if (blip.Brick == brick)
                {
                    ClearSelection();
                    _selectedBlip = blip;
                    UpdateControls();
                    return;
                }
        }

        private void ClearSelection()
        {
            _selectedBlip?.Brick.GetComponent<RadarBrick>().SetSelected(false);
            _selectedBlip = null;
        }

        public void ToggleLock()
        {
            if (_radar.Mode == RadarMode.Acquiring)
                return;

            if (_radar.Mode == RadarMode.Stt)
            {
                _radar.BreakLock();
                ClearSelection();
            }
            else if (_selectedBlip.HasValue && !_radar.TryAcquire(_selectedBlip.Value.Return))
                ClearSelection();

            UpdateControls();
        }

        private void UpdateControls()
        {
            Vector2 range = _radar.ScanZone;
            scanRangeText.text = $"{range.x:0.#}° × {range.y:0.#}°";
            
            lockButton.interactable = _radar.Mode == RadarMode.Stt || (_radar.Mode == RadarMode.Ltws && _selectedBlip.HasValue);
            lockText.text = _radar.Mode switch
            {
                RadarMode.Acquiring => "Acquiring",
                RadarMode.Stt => "Break",
                _ => "Lock"
            };
        }

        private void UpdateScanZone()
        {
            scanZone.gameObject.SetActive(_radar.Mode == RadarMode.Ltws);
            
            Rect area = bScope.rect;
            float angleScale = area.width / _radar.FoR;
            scanZone.sizeDelta = new Vector2(_radar.ScanZone.x * angleScale, 0f);
            scanZone.anchoredPosition = new Vector2(_radar.ScanCenter.x * angleScale, 0f);
        }

        private void UpdateBlips()
        {
            if (_displayScanIndex != _radar.ScanRangeIndex || _displayScanCenter != _radar.ScanCenter)
                ClearBlips();

            _displayScanIndex = _radar.ScanRangeIndex;
            _displayScanCenter = _radar.ScanCenter;

            double now = Time.timeAsDouble, maximumAge = _radar.ScanCycleDuration + 1d;
            for (int i = _blips.Count - 1; i >= 0; i--)
            {
                RadarBlip blip = _blips[i];
                if (now - blip.Return.Timestamp > maximumAge)
                {
                    RemoveBrick(blip.Brick);
                    _blips.RemoveAt(i);
                    continue;
                }

                bool visible = TryGetBrickPosition(blip.Return, out Vector2 position);
                blip.Brick.gameObject.SetActive(visible);
                if (visible)
                    blip.Brick.anchoredPosition = position;
            }

            IReadOnlyList<RadarReturn> returns = _radar.Returns;
            if (returns.Count == 0 || returns[0].Timestamp <= _lastReturnTime)
                return;

            _lastReturnTime = returns[0].Timestamp;
            foreach (RadarReturn radarReturn in returns)
                if (now - radarReturn.Timestamp <= maximumAge && TryGetBrickPosition(radarReturn, out Vector2 position))
                {
                    RectTransform brick = GetBrick();
                    brick.anchoredPosition = position;
                    _blips.Add(new RadarBlip
                    {
                        Return = radarReturn,
                        Brick = brick
                    });
                }
        }

        private bool TryGetBrickPosition(RadarReturn measurement, out Vector2 position)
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

        private RectTransform GetBrick()
        {
            RectTransform brick = _unusedBricks.Count > 0 ? _unusedBricks.Pop() : Instantiate(radarBrickPrefab, radarBrickPrefab.parent);
            brick.GetComponent<RadarBrick>().Initialize(this);
            brick.SetAsLastSibling();
            brick.gameObject.SetActive(true);
            return brick;
        }

        private void RemoveBrick(RectTransform brick)
        {
            if (_selectedBlip.HasValue && _selectedBlip.Value.Brick == brick)
                ClearSelection();

            brick.gameObject.SetActive(false);
            _unusedBricks.Push(brick);
        }

        private void ClearBlips()
        {
            foreach (RadarBlip blip in _blips)
                RemoveBrick(blip.Brick);

            _blips.Clear();
        }
    }
}