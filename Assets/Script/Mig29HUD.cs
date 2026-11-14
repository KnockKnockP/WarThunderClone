using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class Mig29HUD : AircraftHUD
    {
        [Header("MiG-29"), SerializeField] private Text speedText = null;
        [SerializeField] private Text altitudeText = null;
        [SerializeField] private RectTransform speedLine = null, speedArrow = null;

        [Header("Gun"), SerializeField] private GameObject ammoBox = null;
        [SerializeField] private Text ammoText = null;

        [Header("Missile"), SerializeField] private GameObject weaponIndicator = null;
        [SerializeField] private GameObject puskRazreshon = null;

        private void LateUpdate()
        {
            UpdateTelemetry();
            UpdateSpeedArrow();
            UpdateWeaponMode();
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

        private void UpdateWeaponMode()
        {
            ammoBox.SetActive(false);
            weaponIndicator.SetActive(false);
            puskRazreshon.SetActive(false);
            
            if (Aircraft.SelectedWeapon == Gun.Weapon)
                UpdateGunMode();
            else
                UpdateMissileMode();
        }

        private void UpdateGunMode()
        {
            ammoBox.SetActive(true);
            
            UpdateGunPipper();
            ammoText.text = Mathf.Clamp(Gun.AmmoCapacity > 0 ? Mathf.CeilToInt(Gun.Ammo * 4f / Gun.AmmoCapacity) : 0,
                                        0,
                                        4).ToString();
        }

        private void UpdateMissileMode()
        {
            weaponIndicator.SetActive(true);

            IrMissile missile = Aircraft.GetNextWeapon() as IrMissile;
            puskRazreshon.SetActive(missile != null &&
                                    !missile.Launched &&
                                    missile.Seeker.HasIrSource);
        }
    }
}