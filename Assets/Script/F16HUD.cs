using System.Globalization;
using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class F16HUD : AircraftHUD
    {
        [Header("F-16"), SerializeField] private TMP_Text speedText = null;
        [SerializeField] private TMP_Text altitudeText = null,
                                          machText = null,
                                          currentGText = null,
                                          maximumGText = null;

        [Header("Weapons"), SerializeField] private TMP_Text modeText = null;
        [SerializeField] private RectTransform boresight = null,
                                               ccipLine = null,
                                               ccipLineEnd = null,
                                               bombPipper = null,
                                               bombCcipLineEnd = null,
                                               cagedSeeker = null,
                                               uncagedSeeker = null;

        [Header("HARM"), SerializeField] private UiBorder harmBox = null;

        [Header("Radar"), SerializeField] private RectTransform targetBox = null;
        [SerializeField] private TMP_Text rangeText = null;

        protected override void UpdateDisplay()
        {
            speedText.text = Mathf.RoundToInt(UnitConvertor.MetresPerSecondToKnots(Aircraft.Speed)).ToString();
            altitudeText.text = Mathf.RoundToInt(UnitConvertor.MetresToFeet(Aircraft.Altitude)).ToString("N0", CultureInfo.InvariantCulture);

            machText.text = $"{Aircraft.Mach:F2}";

            currentGText.text = $"{Aircraft.GForce:F2}";
            maximumGText.text = $"{Aircraft.MaximumNormalGForce:F2}";

            Pipper.gameObject.SetActive(false);
            bombPipper.gameObject.SetActive(false);
            ccipLine.gameObject.SetActive(false);
            targetBox.gameObject.SetActive(false);
            rangeText.gameObject.SetActive(false);
            cagedSeeker.gameObject.SetActive(false);
            uncagedSeeker.gameObject.SetActive(false);
            harmBox.gameObject.SetActive(false);
            
            UpdateBoresight();
            UpdateWeaponMode();
            UpdateRadarTrack();
        }

        private void UpdateBoresight()
        {
            bool visible = TryProjectToHud(HudCamera.transform.position + Aircraft.transform.forward * HudCamera.farClipPlane, out Vector2 position);
            boresight.gameObject.SetActive(visible);
            if (visible)
                boresight.anchoredPosition = position;
        }

        private void UpdateWeaponMode()
        {
            modeText.text = "NAV";
            if (Aircraft.SelectedWeapon == WeaponType.Mk_82)
                UpdateBombMode();
            else if (Aircraft.SelectedWeapon == Gun.Weapon)
                UpdateGunMode();
            else if (Aircraft.SelectedWeapon is WeaponType.AIM_9L or WeaponType.AIM_9M)
                UpdateSidewinderMode();
            else if (Aircraft.SelectedWeapon == WeaponType.AGM_88C)
                UpdateHarmMode();
        }

        private void UpdateRadarTrack()
        {
            AircraftRadar radar = Aircraft.Radar;
            if (radar.Mode != RadarMode.Stt || !radar.AcquiredReturn.HasValue)
                return;

            RadarReturn radarReturn = radar.AcquiredReturn.Value;
            rangeText.text = $"F{UnitConvertor.MetresToNauticalMiles(radarReturn.Range):000.0}";
            rangeText.gameObject.SetActive(true);

            if (!TryProjectToHud(radarReturn.Position, out Vector2 position))
                return;

            targetBox.anchoredPosition = position;
            targetBox.gameObject.SetActive(true);
        }

        private void UpdateBombMode()
        {
            if (Aircraft.GetNextWeapon() is not Bomb bomb ||
                !bomb.TryGetImpactPoint(Aircraft.GetPointVelocity(bomb.ReleasePosition), out Vector3 impactPoint) ||
                !TryProjectToHud(impactPoint, out Vector2 position))
                return;
            
            modeText.text = "CCIP";
            bombPipper.anchoredPosition = position;
            bombPipper.gameObject.SetActive(true);
            
            Vector2 direction = (Vector2)bombPipper.parent.InverseTransformPoint(boresight.position) - position;
            bombPipper.localRotation = Quaternion.Euler(0f, 
                                                        0f, 
                                                        Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            UpdateCcipLine(bombCcipLineEnd);
        }

        private void UpdateCcipLine(RectTransform lineEnd)
        {
            Vector2 start = ccipLine.parent.InverseTransformPoint(boresight.position),
                    end = ccipLine.parent.InverseTransformPoint(lineEnd.position),
                    direction = end - start;
            ccipLine.anchoredPosition = start;
            ccipLine.sizeDelta = new Vector2(ccipLine.sizeDelta.x, direction.magnitude);

            const float verticalAxisOffsetDegrees = 90f;
            ccipLine.localRotation = Quaternion.Euler(0f,
                                                      0f,
                                                      Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - verticalAxisOffsetDegrees);
            ccipLine.gameObject.SetActive(true);
        }
        
        private void UpdateGunMode()
        {
            modeText.text = "STRF";
            if (!SetPipperPosition(Gun.GetPredictionPoint()))
                return;
            
            UpdateCcipLine(ccipLineEnd);
        }
        
        private void UpdateSidewinderMode()
        {
            modeText.text = Aircraft.Ammo > 0 ? $"{Aircraft.Ammo} SRM" : "AAM";
            if (Hmd != null && Hmd.IsVisible)
                return;

            if (Aircraft.GetNextWeapon() is not IrMissile missile)
                return;

            IrSeeker seeker = missile.Seeker;
            bool hasIrSource = seeker != null && seeker.HasIrSource;
            Vector3 direction = seeker != null ? seeker.AimDirection : Aircraft.transform.forward;
            if (!TryProjectToHud(HudCamera.transform.position + direction, out Vector2 position))
                return;

            RectTransform symbol = hasIrSource ? uncagedSeeker : cagedSeeker;
            symbol.anchoredPosition = position;
            symbol.gameObject.SetActive(true);
        }
        
        private void UpdateHarmMode()
        {
            modeText.text = "HARM";
            harmBox.gameObject.SetActive(true);

            const float harmFlashRate = 5f;
            Agm88Seeker seeker = (Aircraft.GetNextWeapon() as Agm88Script)?.Seeker;
            bool hasTarget = seeker != null && seeker.SelectedContact != null;
            harmBox.enabled = !hasTarget || Mathf.Repeat(Time.time * harmFlashRate, 1f) < 0.5f;
        }
    }
}