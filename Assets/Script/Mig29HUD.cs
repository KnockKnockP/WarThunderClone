using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class Mig29HUD : AircraftHUD
    {
        [Header("MiG-29"), SerializeField] private Text speedText;
        [SerializeField] private Text altitudeText;
        [SerializeField] private RectTransform speedLine, speedArrow;

        [Header("Gun"), SerializeField] private GameObject ammoBox;
        [SerializeField] private Text ammoText;

        private void LateUpdate()
        {
            UpdateTelemetry();
            UpdateSpeedArrow();
            UpdateGun();
        }

        private void UpdateTelemetry()
        {
            speedText.text = Mathf.RoundToInt(UnitConvertor.MetresPerSecondToKilometresPerHour(Aircraft.Speed)).ToString();
            altitudeText.text = Mathf.RoundToInt(Aircraft.Altitude).ToString();
        }

        private void UpdateSpeedArrow()
        {
            float direction = Mathf.Abs(Aircraft.SpeedChangeRate) <= 3f ? 0f : Mathf.Sign(Aircraft.SpeedChangeRate);
            speedArrow.anchoredPosition = new Vector2(direction * speedLine.rect.width * 0.5f, speedArrow.anchoredPosition.y);
        }

        private void UpdateGun()
        {
            bool gunMode = Aircraft.SelectedWeapon == Gun.Weapon;
            ammoBox.SetActive(gunMode);
            if (!gunMode)
            {
                Pipper.gameObject.SetActive(false);
                return;
            }

            UpdateGunPipper();
            ammoText.text = Mathf.Clamp(Gun.AmmoCapacity > 0 ? Mathf.CeilToInt(Gun.Ammo * 4f / Gun.AmmoCapacity) : 0,
                                        0,
                                        4).ToString();
        }
    }
}