using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class F14HUD : AircraftHUD
    {
        [Header("F-14"), SerializeField] private TMP_Text ammoText = null;
        [SerializeField] private RectTransform ccipLine = null;
        [SerializeField] private Sprite boresightSprite = null, sttSprite = null;

        private void LateUpdate() => UpdateWeaponMode();

        private void UpdateWeaponMode()
        {
            ammoText.gameObject.SetActive(false);
            Pipper.gameObject.SetActive(false);
            ccipLine.gameObject.SetActive(false);

            if (Aircraft.SelectedWeapon == Gun.Weapon)
                UpdateGunMode();
            else switch (Aircraft.SelectedWeapon)
            {
                case WeaponType.AIM_9L:
                    UpdateSidewinderMode();
                    break;

                case WeaponType.AIM_7M:
                    UpdateRadarMissileMode("SP");
                    break;

                case WeaponType.AIM_54C:
                    UpdateRadarMissileMode("PH");
                    break;
                
                case WeaponType.Mk_82:
                    UpdateOrdnanceMode();
                    break;
            }
        }

        private void UpdateGunMode()
        {
            ammoText.gameObject.SetActive(true);
            ammoText.text = $"G\n{Aircraft.Ammo / 100}";
            
            UpdateGunPipper();
        }

        private void UpdateSidewinderMode()
        {
            ammoText.gameObject.SetActive(true);
            ammoText.text = $"SW\n{Aircraft.Ammo}";

            IrMissile missile = Aircraft.GetNextWeapon() as IrMissile;
            IrSeeker seeker = missile != null ? missile.Seeker : null;
            bool hasIrSource = seeker != null && seeker.HasIrSource;
            PipperImage.sprite = hasIrSource ? PipperSprite : boresightSprite;

            Vector3 direction = hasIrSource ? seeker.IrSourceDirection : Aircraft.transform.forward;
            SetPipperPosition(HudCamera.transform.position + direction);
        }

        private void UpdateRadarMissileMode(string label)
        {
            ammoText.gameObject.SetActive(true);
            ammoText.text = $"{label}\n{Aircraft.Ammo}";

            AircraftRadar radar = Aircraft.Radar;
            if (radar == null ||
                radar.Mode != RadarMode.Stt ||
                !radar.AcquiredReturn.HasValue)
                return;

            PipperImage.sprite = sttSprite;
            if (SetPipperPosition(radar.AcquiredReturn.Value.Position))
                ClampSttPipper();
        }

        private void ClampSttPipper()
        {
            Rect area = ((RectTransform)Pipper.parent).rect;
            Vector2 position = Pipper.anchoredPosition;
            position.x = Mathf.Clamp(position.x,
                                     area.xMin,
                                     area.xMax);
            position.y = Mathf.Clamp(position.y,
                                     area.yMin,
                                     area.yMax);
            Pipper.anchoredPosition = position;
        }

        private void UpdateOrdnanceMode()
        {
            ammoText.gameObject.SetActive(true);
            ammoText.text = "ORD";
            PipperImage.sprite = PipperSprite;

            Bomb bomb = Aircraft.GetNextWeapon() as Bomb;
            if (bomb != null &&
                bomb.TryGetImpactPoint(Aircraft.GetPointVelocity(bomb.ReleasePosition), out Vector3 impactPoint) &&
                SetPipperPosition(impactPoint))
                SetCcipLine(impactPoint);
        }

        private void SetCcipLine(Vector3 impactPoint)
        {
            Vector3 screenUp = HudCamera.WorldToScreenPoint(impactPoint + Vector3.up) - HudCamera.WorldToScreenPoint(impactPoint);
            ccipLine.anchoredPosition = Pipper.anchoredPosition;
            ccipLine.localRotation = Quaternion.Euler(0f,
                                                      0f,
                                                      Mathf.Atan2(screenUp.y, screenUp.x) * Mathf.Rad2Deg - 90f);
            ccipLine.gameObject.SetActive(true);
        }
    }
}