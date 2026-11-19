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

        [Header("Ordnance"), SerializeField] private Text weaponIndicator = null;
        [SerializeField] private GameObject puskRazreshon = null;
        [SerializeField] private RectTransform ccipLine = null;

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
            weaponIndicator.gameObject.SetActive(false);
            puskRazreshon.SetActive(false);
            Pipper.gameObject.SetActive(false);
            ccipLine.gameObject.SetActive(false);
            
            if (Aircraft.SelectedWeapon == Gun.Weapon)
                UpdateGunMode();
            else if (Aircraft.SelectedWeapon == WeaponType.FAB_250)
                UpdateBombMode();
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
            weaponIndicator.gameObject.SetActive(true);
            weaponIndicator.text = "73";

            IrMissile missile = Aircraft.GetNextWeapon() as IrMissile;
            puskRazreshon.SetActive(missile != null &&
                                    !missile.Launched &&
                                    missile.Seeker.HasIrSource);
        }

        private void UpdateBombMode()
        {
            weaponIndicator.gameObject.SetActive(true);
            weaponIndicator.text = "АБ";

            if (!UpdateBombPipper(out _))
                return;

            Vector3 boresight = HudCamera.transform.position + Aircraft.transform.forward;
            if (!TryProjectToHud(boresight, out Vector2 fixedCenter))
                return;

            Vector2 toCenter = fixedCenter - Pipper.anchoredPosition;
            if (toCenter == Vector2.zero)
                toCenter = Vector2.up;
            else
                toCenter -= (Vector2)ccipLine.localPosition;

            ccipLine.localRotation = Quaternion.Euler(0f,
                                                      0f,
                                                      Vector2.SignedAngle(Vector2.up, toCenter));
            ccipLine.gameObject.SetActive(true);
        }
    }
}