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
                                               ccipLineEnd = null;

        private void LateUpdate()
        {
            if (Aircraft == null)
                return;

            speedText.text = Mathf.RoundToInt(UnitConvertor.MetresPerSecondToKnots(Aircraft.Speed)).ToString();
            altitudeText.text = Mathf.RoundToInt(UnitConvertor.MetresToFeet(Aircraft.Altitude)).ToString("N0", CultureInfo.InvariantCulture);

            machText.text = $"{Aircraft.Mach:F2}";

            currentGText.text = $"{Aircraft.GForce:F2}";
            maximumGText.text = $"{Aircraft.MaximumNormalGForce:F2}";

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
            bool gunMode = Gun != null && Aircraft.SelectedWeapon == Gun.Weapon;
            modeText.text = gunMode ? "STRF" : "NAV";
            Pipper.gameObject.SetActive(false);
            ccipLine.gameObject.SetActive(false);

            if (!gunMode || !SetPipperPosition(Gun.GetPredictionPoint()) || !boresight.gameObject.activeSelf)
                return;

            Vector2 start = ccipLine.parent.InverseTransformPoint(boresight.position),
                    end = ccipLine.parent.InverseTransformPoint(ccipLineEnd.position),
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