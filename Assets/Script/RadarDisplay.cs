using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class RadarDisplay : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private RectTransform bScope = null;
        [SerializeField] private RectTransform scanZone = null,
                                               radarBrickPrefab = null,
                                               elevationIndicator = null;
        [SerializeField] private TMP_Text scanRangeText = null,
                                          displayRangeText = null,
                                          modeText = null,
                                          sttText = null,
                                          lockText = null;
        [SerializeField] private Button decreaseRangeButton = null,
                                        increaseRangeButton = null,
                                        lockButton = null;
        private AircraftScript _aircraft;
        private AircraftRadar _radar;
        private readonly List<RadarBlip> _blips = new();
        private readonly Stack<RectTransform> _unusedBricks = new();
        //s
        private double _lastReturnTime = double.NegativeInfinity;
        private Vector2 _displayScanCenter;
        private int _displayScanIndex = -1;
        private RadarBlip? _selectedBlip;

        private void Update()
        {
            Vector2 input = GameInput.RadarSlew.ReadValue<Vector2>();
            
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
            _aircraft = aircraft;
            _radar = aircraft.Radar;
            ClearBlips();
            _lastReturnTime = double.NegativeInfinity;
            
            UpdateScanZone();
            UpdateControls();
        }

        public void CycleScanZone() => _radar.CycleScanZone();

        public void CenterScan() => _radar.CenterScan();

        public void DecreaseDisplayRange() => ChangeDisplayRange(-1);

        public void IncreaseDisplayRange() => ChangeDisplayRange(1);

        private void ChangeDisplayRange(int direction)
        {
            _radar.ChangeDisplayRange(direction);
            UpdateBlips();
            UpdateControls();
        }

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
            displayRangeText.text = _aircraft.PreferredUnit == PreferredUnit.Metric ? $"{UnitConvertor.MetresToKilometres(_radar.DisplayRange):0.#} km" : $"{UnitConvertor.MetresToNauticalMiles(_radar.DisplayRange):0.#} nmi";
            decreaseRangeButton.interactable = _radar.CanDecreaseDisplayRange;
            increaseRangeButton.interactable = _radar.CanIncreaseDisplayRange;

            modeText.text = _radar.Mode switch
            {
                RadarMode.Acquiring => "ACQ",
                RadarMode.Stt => "STT",
                _ => "LTWS"
            };
            
            lockButton.interactable = _radar.Mode == RadarMode.Stt || (_radar.Mode == RadarMode.Ltws && _selectedBlip.HasValue);
            lockText.text = _radar.Mode switch
            {
                RadarMode.Acquiring => "Acquiring",
                RadarMode.Stt => "Break",
                _ => "Lock"
            };

            UpdateSttTelemetry();
        }

        private void UpdateSttTelemetry()
        {
            bool tracking = _radar.Mode == RadarMode.Stt && _radar.AcquiredReturn.HasValue;
            sttText.gameObject.SetActive(tracking);
            if (!tracking)
                return;

            RadarReturn target = _radar.AcquiredReturn.Value;
            float closureRate = -target.RangeRate;
            sttText.text = _aircraft.PreferredUnit == PreferredUnit.Metric ? $"{UnitConvertor.MetresToKilometres(target.Range):0} km\n" +
                                                                             $"{target.Position.y:0} m\n" +
                                                                             $"{UnitConvertor.MetresPerSecondToKilometresPerHour(closureRate):+0;-0;0} km/h" : $"{UnitConvertor.MetresToNauticalMiles(target.Range):0} nmi\n" +
                                                                                                                                                               $"{UnitConvertor.MetresToFeet(target.Position.y):0} ft\n" +
                                                                                                                                                               $"{UnitConvertor.MetresPerSecondToKnots(closureRate):+0;-0;0} kt";
        }

        private void UpdateScanZone()
        {
            scanZone.gameObject.SetActive(_radar.Mode == RadarMode.Ltws);
            
            Rect area = bScope.rect;
            float angleScale = area.width / _radar.FoR;
            scanZone.sizeDelta = new Vector2(_radar.ScanZone.x * angleScale, 0f);
            scanZone.anchoredPosition = new Vector2(_radar.ScanCenter.x * angleScale, 0f);
            
            UpdateElevationIndicator();
        }

        private void UpdateElevationIndicator()
        {
            Rect area = bScope.rect;
            float height = Mathf.Lerp(area.yMin,
                                      area.yMax,
                                      _radar.ScanCenter.y / 180f + 0.5f);
            elevationIndicator.anchoredPosition = new Vector2(elevationIndicator.anchoredPosition.x, bScope.anchoredPosition.y + height);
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
                else if (_selectedBlip.HasValue && _selectedBlip.Value.Brick == blip.Brick)
                    ClearSelection();
            }

            IReadOnlyList<RadarReturn> returns = _radar.Returns;
            if (returns.Count == 0 || returns[0].Timestamp <= _lastReturnTime)
                return;

            _lastReturnTime = returns[0].Timestamp;
            foreach (RadarReturn radarReturn in returns)
            {
                if (now - radarReturn.Timestamp > maximumAge)
                    continue;

                RectTransform brick = GetBrick();
                bool visible = TryGetBrickPosition(radarReturn, out Vector2 position);
                brick.gameObject.SetActive(visible);
                if (visible)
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
            if (measurement.Range < 0f || measurement.Range > _radar.DisplayRange)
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
                                              measurement.Range / _radar.DisplayRange));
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