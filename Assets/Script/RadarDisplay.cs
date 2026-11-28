using System.Collections.Generic;
using static System.Linq.Enumerable;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class RadarDisplay : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private RectTransform bScope = null;
        [SerializeField] private HasDisplay hasDisplay = null;
        [SerializeField] private RectTransform scanZone = null,
                                               radarBrickPrefab = null,
                                               azimuthIndicator = null;
        [SerializeField] private TMP_Text scanRangeText = null,
                                          displayRangeText = null,
                                          modeText = null,
                                          sttText = null,
                                          lockText = null,
                                          dataLinkText = null,
                                          lowerElevationIndicator = null,
                                          upperElevationIndicator = null,
                                          elevationScanIndicator = null;
        [SerializeField] private Button decreaseRangeButton = null,
                                        increaseRangeButton = null,
                                        lockButton = null,
                                        cycleScanButton = null,
                                        centerScanButton = null;
        private AircraftScript _aircraft;
        private AircraftRadar _radar;
        private readonly List<RadarBrick> _bricks = new();
        private readonly StringBuilder _dataLinkText = new();
        //s
        private double _lastReturnTime = double.NegativeInfinity;
        private Vector2 _displayScanCenter;
        private int _displayScanIndex = -1;
        private RadarBrick _selectedBrick;
        private bool ShowingHas => _aircraft != null && _aircraft.SelectedWeapon == WeaponType.AGM_88C;

        private void Update()
        {
            if (ShowingHas)
                return;
            
            const float slewDegreesPerSecond = 40f;
            Vector2 input = GameInput.RadarSlew.ReadValue<Vector2>();
            if (input != Vector2.zero)
                _radar.MoveScanCenter(Vector2.ClampMagnitude(input, 1f) * (Time.deltaTime * slewDegreesPerSecond));
        }

        private void LateUpdate() => UpdateDisplay();

        private void OnDisable()
        {
            ClearBricks();
            hasDisplay.gameObject.SetActive(false);
            _lastReturnTime = double.NegativeInfinity;
            dataLinkText.text = string.Empty;
            dataLinkText.gameObject.SetActive(false);
        }

        internal void Initialize(AircraftScript aircraft)
        {
            ClearBricks();
            _aircraft = aircraft;
            _radar = aircraft.Radar;
            _lastReturnTime = double.NegativeInfinity;
            
            UpdateDisplay();
        }

        public void CycleScanZone()
        {
            if (!ShowingHas)
                _radar.CycleScanZone();
        }

        public void CenterScan()
        {
            if (!ShowingHas)
                _radar.CenterScan();
        }

        public void DecreaseDisplayRange() => ChangeDisplayRange(-1);

        public void IncreaseDisplayRange() => ChangeDisplayRange(1);

        private void ChangeDisplayRange(int direction)
        {
            if (ShowingHas)
                return;

            _radar.ChangeDisplayRange(direction);
            UpdateBricks();
            UpdateControls();
        }

        internal void SelectBrick(RadarBrick brick)
        {
            if (ShowingHas || !_bricks.Contains(brick) || !_radar.TrySelectReturn(brick.Return))
                return;

            if (_selectedBrick != null)
                _selectedBrick.SetSelected(false);
            
            _selectedBrick = brick;
            _selectedBrick.SetSelected(true);
            UpdateControls();
        }

        private void ClearSelection()
        {
            if (_selectedBrick != null)
                _selectedBrick.SetSelected(false);
            
            _selectedBrick = null;
            _radar?.ClearSelection();
        }

        public void ToggleLock()
        {
            if (ShowingHas || _radar.Mode is RadarMode.Acquiring or RadarMode.Acm)
                return;

            if (_radar.Mode == RadarMode.Stt)
            {
                _radar.BreakLock();
                ClearSelection();
            }
            else if (_radar.TryGetSelectedReturn(out RadarReturn radarReturn) && !_radar.TryAcquire(radarReturn))
                ClearSelection();

            UpdateControls();
        }

        private void UpdateDisplay()
        {
            bool showingHas = ShowingHas;
            hasDisplay.gameObject.SetActive(showingHas);
            
            cycleScanButton.gameObject.SetActive(!showingHas);
            centerScanButton.gameObject.SetActive(!showingHas);
            lockButton.gameObject.SetActive(!showingHas);
            
            decreaseRangeButton.gameObject.SetActive(!showingHas);
            increaseRangeButton.gameObject.SetActive(!showingHas);
            displayRangeText.gameObject.SetActive(!showingHas);
            
            azimuthIndicator.gameObject.SetActive(!showingHas);
            lowerElevationIndicator.gameObject.SetActive(!showingHas);
            upperElevationIndicator.gameObject.SetActive(!showingHas);
            elevationScanIndicator.gameObject.SetActive(!showingHas);

            if (showingHas)
            {
                Agm88Seeker seeker = (_aircraft.GetNextWeapon() as Agm88Script)?.Seeker;
                hasDisplay.SetSeeker(seeker);
                foreach (RadarBrick brick in _bricks.Where(brick => brick != null))
                    brick.gameObject.SetActive(false);

                scanZone.gameObject.SetActive(false);
                sttText.gameObject.SetActive(false);
                dataLinkText.gameObject.SetActive(false);
                
                modeText.text = "HAS";
                return;
            }

            UpdateScanZone();
            UpdateBricks();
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
                RadarMode.Acm => "ACM",
                RadarMode.Stt => "STT",
                _ => "LTWS"
            };
            
            lockButton.interactable = _radar.Mode == RadarMode.Stt || (_radar.Mode == RadarMode.Ltws && _radar.SelectedReturn.HasValue);
            lockText.text = _radar.Mode switch
            {
                RadarMode.Acquiring => "Acquiring",
                RadarMode.Acm => "Acquiring",
                RadarMode.Stt => "Break",
                _ => "Lock"
            };

            UpdateSttTelemetry();
            UpdateDataLinkTelemetry();
        }

        private void UpdateDataLinkTelemetry()
        {
            _dataLinkText.Clear();
            foreach (RadarMissileLink link in _radar.MissileLinks)
            {
                float? seconds = link.CountdownSeconds;
                if (!seconds.HasValue)
                    continue;

                if (_dataLinkText.Length > 0)
                    _dataLinkText.Append('\n');

                _dataLinkText.Append($"{link.Number}: {Mathf.CeilToInt(seconds.Value)}s");
            }

            dataLinkText.SetText(_dataLinkText);
            dataLinkText.gameObject.SetActive(_dataLinkText.Length > 0);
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
            
            UpdateAzimuthIndicator();
            UpdateElevationIndicators();
        }

        private void UpdateAzimuthIndicator()
        {
            Rect area = bScope.rect;
            float halfWidth = azimuthIndicator.rect.width * 0.5f, position = Mathf.Lerp(area.xMin + halfWidth,
                                                                                        area.xMax - halfWidth,
                                                                                        _radar.AntennaAzimuth / _radar.FoR + 0.5f);
            azimuthIndicator.anchoredPosition = new Vector2(position, 0f);
        }

        private void UpdateElevationIndicators()
        {
            Vector2 bounds = _radar.ElevationScanBounds;
            float range = _radar.AcquiredReturn?.Range ?? _radar.SelectedReturn?.Range ?? _radar.DisplayRange;
            UpdateElevationIndicator(lowerElevationIndicator,
                                     bounds.x,
                                     range);
            UpdateElevationIndicator(upperElevationIndicator,
                                     bounds.y,
                                     range);

            RectTransform marker = elevationScanIndicator.rectTransform;
            float height = Mathf.Lerp(lowerElevationIndicator.rectTransform.anchoredPosition.y,
                                      upperElevationIndicator.rectTransform.anchoredPosition.y,
                                      _radar.ElevationScanFraction);
            marker.anchoredPosition = new Vector2(marker.anchoredPosition.x, height);
        }

        private void UpdateElevationIndicator(TMP_Text indicator,
                                              float elevation,
                                              float range)
        {
            Rect area = bScope.rect;
            float height = Mathf.Lerp(area.yMin,
                                      area.yMax,
                                      Mathf.InverseLerp(_radar.MinimumElevation,
                                                        _radar.MaximumElevation,
                                                        elevation));
            RectTransform marker = indicator.rectTransform;
            marker.anchoredPosition = new Vector2(marker.anchoredPosition.x, bScope.anchoredPosition.y + height);

            float altitude = _aircraft.Altitude + range * Mathf.Sin(elevation * Mathf.Deg2Rad);
            if (_aircraft.PreferredUnit == PreferredUnit.Imperial)
                altitude = UnitConvertor.MetresToFeet(altitude);

            indicator.text = $"{altitude / 1000f:0} >";
        }

        private void UpdateBricks()
        {
            if (_displayScanIndex != _radar.ScanRangeIndex || _displayScanCenter != _radar.ScanCenter)
                ClearBricks();

            if (_selectedBrick != null && !_radar.SelectedReturn.HasValue)
                ClearSelection();

            _displayScanIndex = _radar.ScanRangeIndex;
            _displayScanCenter = _radar.ScanCenter;

            double now = Time.timeAsDouble;
            float maximumAge = _radar.ReturnLifetime;
            for (int i = _bricks.Count - 1; i >= 0; i--)
            {
                RadarBrick brick = _bricks[i];
                if (brick == null || now - brick.Return.Timestamp > maximumAge)
                {
                    RemoveBrick(brick);
                    _bricks.RemoveAt(i);
                    continue;
                }

                bool visible = TryGetBrickPosition(brick.Return, out Vector2 position);
                brick.gameObject.SetActive(visible);
                if (visible)
                    ((RectTransform)brick.transform).anchoredPosition = position;
                else if (_selectedBrick == brick)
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

                RadarBrick brick = Instantiate(radarBrickPrefab, radarBrickPrefab.parent).GetComponent<RadarBrick>();
                brick.Initialize(this, radarReturn);
                
                bool visible = TryGetBrickPosition(radarReturn, out Vector2 position);
                brick.gameObject.SetActive(visible);
                if (visible)
                    ((RectTransform)brick.transform).anchoredPosition = position;

                _bricks.Add(brick);
            }
        }

        private bool TryGetBrickPosition(RadarReturn measurement, out Vector2 position)
        {
            position = Vector2.zero;
            if (measurement.Range > _radar.DisplayRange)
                return false;

            Vector3 direction = Quaternion.Inverse(_radar.ScanRotation) * measurement.Direction;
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

        private void RemoveBrick(RadarBrick brick)
        {
            if (_selectedBrick == brick)
                ClearSelection();

            if (brick != null)
                Destroy(brick.gameObject);
        }

        private void ClearBricks()
        {
            ClearSelection();
            foreach (RadarBrick brick in _bricks)
                RemoveBrick(brick);

            _bricks.Clear();
        }
    }
}