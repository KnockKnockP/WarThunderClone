using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class F15HUD : AircraftHUD
    {
        [Header("F-15"), SerializeField] private TMP_Text speedText = null;
        [SerializeField] private TMP_Text altitudeText = null,
                                          aoaText = null,
                                          machText = null,
                                          currentGText = null;

        [Header("Weapons"), SerializeField] private TMP_Text commandText = null;
        [SerializeField] private TMP_Text ammoText = null, modeText = null;
        [SerializeField] private RectTransform boresight = null, ccipLine = null;

        [Header("Sidewinder"), SerializeField] private RectTransform seekerCircle = null;
        [SerializeField] private TMP_Text uncagedText = null;

        [Header("Radar"), SerializeField] private RectTransform targetBox = null;
        [SerializeField] private TMP_Text rangeText = null, targetAltitudeText = null;

        private void Awake() => altitudeText.richText = true;

        protected override void UpdateDisplay()
        {
            UpdateBoresight(boresight);
            UpdateSymbology();

            if (Aircraft.SelectedWeapon == WeaponType.Mk_82 && Pipper.gameObject.activeSelf)
                SetCcipLine(ccipLine,
                            Pipper.position,
                            boresight.position);
        }

        internal void RefreshDisplay() => UpdateSymbology();

        private void UpdateSymbology()
        {

            string altitude = Mathf.RoundToInt(UnitConvertor.MetresToFeet(Aircraft.Altitude)).ToString();
            int largeDigitCount = Mathf.Max(0, altitude.Length - 3);

            speedText.text = Mathf.RoundToInt(UnitConvertor.MetresPerSecondToKnots(Aircraft.Speed)).ToString();
            altitudeText.text = $"{altitude[..largeDigitCount]}<size=75%>{altitude[largeDigitCount..]}</size>";
            aoaText.text = $"α {Aircraft.AoA:0.0}";
            machText.text = $"{Aircraft.Mach:#.000}";
            currentGText.text = $"{Aircraft.GForce:0.0} {Aircraft.MaximumNormalGForce:0.0}G";

            UpdateWeaponMode();
        }

        private void UpdateWeaponMode()
        {
            commandText.gameObject.SetActive(false);
            ammoText.gameObject.SetActive(false);
            modeText.gameObject.SetActive(false);
            Pipper.gameObject.SetActive(false);
            ccipLine.gameObject.SetActive(false);
            targetBox.gameObject.SetActive(false);
            rangeText.gameObject.SetActive(false);
            targetAltitudeText.gameObject.SetActive(false);
            seekerCircle.gameObject.SetActive(false);
            uncagedText.gameObject.SetActive(false);

            if (Aircraft.SelectedWeapon == Gun.Weapon)
                UpdateGunMode();
            else if (Aircraft.SelectedWeapon == WeaponType.Mk_82)
                UpdateBombMode();
            else if (Aircraft.SelectedWeapon is WeaponType.AIM_7M or WeaponType.AIM_9L or WeaponType.AIM_9M)
                UpdateAirToAirMode();
        }

        private void UpdateGunMode()
        {
            commandText.gameObject.SetActive(true);

            ammoText.gameObject.SetActive(true);
            ammoText.text = $"{Gun.Ammo}";

            modeText.gameObject.SetActive(true);
            modeText.text = "GUN SYSG";
            UpdateGunPipper();
        }

        private void UpdateBombMode()
        {
            commandText.gameObject.SetActive(true);

            modeText.gameObject.SetActive(true);
            modeText.text = "CDIP SYSG";

            UpdateBombPipper(out _);
        }

        private void UpdateAirToAirMode()
        {
            ammoText.gameObject.SetActive(true);
            if (Aircraft.SelectedWeapon is WeaponType.AIM_9L or WeaponType.AIM_9M)
                UpdateSidewinderMode();
            else
                ammoText.text = $"M{Aircraft.Ammo}M MS";

            UpdateRadarTrack();
        }

        private void UpdateSidewinderMode()
        {
            char missileType = Aircraft.SelectedWeapon == WeaponType.AIM_9L ? 'L' : 'M';
            ammoText.text = $"S{Aircraft.Ammo}{missileType}";

            if (Aircraft.GetNextWeapon() is not IrMissile missile)
                return;

            IrSeeker seeker = missile.Seeker;
            uncagedText.gameObject.SetActive(seeker.HasIrSource);
            if (!TryProjectToHud(HudCamera.transform.position + seeker.AimDirection, out Vector2 position))
                return;

            seekerCircle.gameObject.SetActive(true);
            seekerCircle.anchoredPosition = position;
        }

        private void UpdateRadarTrack()
        {
            AircraftRadar radar = Aircraft.Radar;
            if (radar.Mode != RadarMode.Stt)
                return;

            RadarReturn radarReturn = radar.AcquiredReturn.Value;
            int altitudeHundreds = Mathf.RoundToInt(UnitConvertor.MetresToFeet(radarReturn.Position.y) / 100f);
            rangeText.gameObject.SetActive(true);
            rangeText.text = $"R {UnitConvertor.MetresToNauticalMiles(radarReturn.Range):00.0}";

            targetAltitudeText.gameObject.SetActive(true);
            targetAltitudeText.text = $"{altitudeHundreds / 10}-{altitudeHundreds % 10}";

            if (!TryProjectToHud(radarReturn.Position, out Vector2 position))
                return;

            targetBox.gameObject.SetActive(true);
            targetBox.anchoredPosition = position;
        }
    }
}