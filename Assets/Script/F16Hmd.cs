using System.Globalization;
using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class F16Hmd : AircraftHmd
    {
        private Canvas _canvas;
        [Header("F-16"), SerializeField] private TMP_Text speedText = null,
                                                          altitudeText = null,
                                                          currentGText = null;

        [Header("Weapons"), SerializeField] private TMP_Text missileText = null;
        [SerializeField] private TMP_Text rangeText = null;
        [SerializeField] private RectTransform seekerDiamond = null;
        private IrSeeker _slavedSeeker;
        protected override bool CanActivate => true;

        private void Awake() => _canvas = GetComponent<Canvas>();

        protected override void UpdateDisplay(bool active)
        {
            UpdateSeeker(active);
            if (!active)
                return;

            speedText.text = Mathf.RoundToInt(UnitConvertor.MetresPerSecondToKnots(Aircraft.Speed)).ToString(CultureInfo.InvariantCulture);
            altitudeText.text = Mathf.RoundToInt(UnitConvertor.MetresToFeet(Aircraft.Altitude)).ToString(CultureInfo.InvariantCulture);
            currentGText.text = Aircraft.GForce.ToString("F1", CultureInfo.InvariantCulture);
            int sidewinderCount = Aircraft.GetAmmo(WeaponType.AIM_9L) + Aircraft.GetAmmo(WeaponType.AIM_9M);
            missileText.text = $"{sidewinderCount} SRM-V";

            AircraftRadar radar = Aircraft.Radar;
            rangeText.text = radar.Mode == RadarMode.Stt && radar.AcquiredReturn.HasValue
                ? "F" + UnitConvertor.MetresToNauticalMiles(radar.AcquiredReturn.Value.Range).ToString("000.0", CultureInfo.InvariantCulture)
                : "XXX";
        }

        private void UpdateSeeker(bool active)
        {
            bool sidewinderSelected = Aircraft.SelectedWeapon is WeaponType.AIM_9L or WeaponType.AIM_9M;
            IrMissile missile = active && sidewinderSelected ? Aircraft.GetNextWeapon() as IrMissile : null;
            IrSeeker seeker = missile != null ? missile.Seeker : null;
            if (_slavedSeeker != seeker)
            {
                if (_slavedSeeker != null)
                    _slavedSeeker.SlavedDirection = null;

                _slavedSeeker = seeker;
            }

            seekerDiamond.gameObject.SetActive(false);
            if (seeker == null)
                return;

            bool hasIrSource = seeker.HasIrSource;
            seeker.SlavedDirection = hasIrSource ? null : ViewDirection;
            Vector3 direction = hasIrSource ? seeker.IrSourceDirection : ViewDirection;
            Vector3 screenPoint = ViewCamera.WorldToScreenPoint(ViewCamera.transform.position + direction);
            if (screenPoint.z <= 0f)
                return;

            Camera canvasCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Display,
                                                                         screenPoint,
                                                                         canvasCamera,
                                                                         out Vector2 position))
                return;

            seekerDiamond.anchoredPosition = position;
            seekerDiamond.gameObject.SetActive(true);
        }
    }
}