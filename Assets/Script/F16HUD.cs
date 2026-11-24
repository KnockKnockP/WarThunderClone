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
                                               bombCcipLineEnd = null;

        private void LateUpdate()
        {
            if (Aircraft == null)
                return;

            speedText.text = Mathf.RoundToInt(UnitConvertor.MetresPerSecondToKnots(Aircraft.Speed)).ToString();
            altitudeText.text = Mathf.RoundToInt(UnitConvertor.MetresToFeet(Aircraft.Altitude)).ToString("N0", CultureInfo.InvariantCulture);

            machText.text = $"{Aircraft.Mach:F2}";

            currentGText.text = $"{Aircraft.GForce:F2}";
            maximumGText.text = $"{Aircraft.MaximumNormalGForce:F2}";

            ccipLine.gameObject.SetActive(false);
            UpdateBoresight();
            UpdateWeaponMode();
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
            Pipper.gameObject.SetActive(false);
            bombPipper.gameObject.SetActive(false);
            ccipLine.gameObject.SetActive(false);

            modeText.text = "NAV";
            if (Aircraft.SelectedWeapon == WeaponType.Mk_82)
                UpdateBombMode();
            else if (Gun != null && Aircraft.SelectedWeapon == Gun.Weapon)
                UpdateGunMode();
        }

        private void UpdateGunMode()
        {
            modeText.text = "STRF";
            if (!SetPipperPosition(Gun.GetPredictionPoint()))
                return;
            
            UpdateCcipLine(ccipLineEnd);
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
    }
}