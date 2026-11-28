using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class F16Hmd : AircraftHmd
    {
        [Header("F-16"), SerializeField] private TMP_Text speedText = null,
                                                          altitudeText = null,
                                                          currentGText = null;
        private Canvas _canvas;
        
        [Header("Weapons"), SerializeField] private TMP_Text missileText = null;
        [SerializeField] private TMP_Text rangeText = null;
        [SerializeField] private RectTransform seekerDiamond = null, cagedSeeker = null;

        [Header("RWR"), SerializeField] private HmdRwrIndicator rwrIndicator = null;
        protected override bool CanActivate => true;

        private void Awake() => _canvas = GetComponent<Canvas>();

        protected override void UpdateDisplay(bool active)
        {
            UpdateSeeker(active);
            if (!active)
                return;

            rwrIndicator.SetData(Aircraft.Rwr, AimDirection);

            speedText.text = $"{Mathf.RoundToInt(UnitConvertor.MetresPerSecondToKnots(Aircraft.Speed))}";
            altitudeText.text = $"{Mathf.RoundToInt(UnitConvertor.MetresToFeet(Aircraft.Altitude))}";
            currentGText.text = $"{Aircraft.GForce:F1}";
            missileText.text = $"{Aircraft.GetAmmo(WeaponType.AIM_9L) + Aircraft.GetAmmo(WeaponType.AIM_9M)} SRM-V";

            AircraftRadar radar = Aircraft.Radar;
            rangeText.text = radar.Mode == RadarMode.Stt && radar.AcquiredReturn.HasValue ? $"F{UnitConvertor.MetresToNauticalMiles(radar.AcquiredReturn.Value.Range):000.0}" : "XXX";
        }

        private void UpdateSeeker(bool active)
        {
            IrSeeker seeker = active && SlavedMissile != null ? SlavedMissile.Seeker : null;
            seekerDiamond.gameObject.SetActive(false);
            cagedSeeker.gameObject.SetActive(false);
            if (seeker == null)
                return;

            Vector3 screenPoint = ViewCamera.WorldToScreenPoint(ViewCamera.transform.position + seeker.AimDirection);
            if (screenPoint.z <= 0f)
                return;

            Camera canvasCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Display,
                                                                         screenPoint,
                                                                         canvasCamera,
                                                                         out Vector2 position))
                return;

            RectTransform symbol = seeker.HasIrSource ? seekerDiamond : cagedSeeker;
            symbol.anchoredPosition = position;
            symbol.gameObject.SetActive(true);
        }
    }
}