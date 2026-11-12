using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class F14HUD : AircraftHUD
    {
        [Header("F-14"), SerializeField] private Text ammoText;
        [SerializeField] private RectTransform ccipLine;
        [SerializeField] private Sprite boresightSprite;

        private void LateUpdate()
        {
            bool gunMode = Gun != null && Aircraft.SelectedWeapon == Gun.Weapon,
                 sidewinderMode = Aircraft.SelectedWeapon == WeaponType.AIM_9L,
                 ordnanceMode = Aircraft.SelectedWeapon == WeaponType.Mk_82;
            ammoText.gameObject.SetActive(gunMode ||
                                          sidewinderMode ||
                                          ordnanceMode);
            if (!ordnanceMode)
                ccipLine.gameObject.SetActive(false);

            if (gunMode)
                UpdateGunDisplay();
            else if (sidewinderMode)
                UpdateSidewinderDisplay();
            else if (ordnanceMode)
                UpdateOrdnanceDisplay();
            else
                Pipper.gameObject.SetActive(false);
        }

        private void UpdateGunDisplay()
        {
            ammoText.text = $"G\n{Aircraft.Ammo / 100}";
            UpdateGunPipper();
        }

        private void UpdateSidewinderDisplay()
        {
            ammoText.text = $"SW\n{Aircraft.Ammo}";

            IrMissile missile = Aircraft.GetNextWeapon() as IrMissile;
            IrSeeker seeker = missile != null ? missile.Seeker : null;
            bool hasIrSource = seeker != null && seeker.HasIrSource;
            PipperImage.sprite = hasIrSource ? PipperSprite : boresightSprite;

            Vector3 direction = hasIrSource ? seeker.IrSourceDirection : Aircraft.transform.forward;
            SetPipperPosition(HudCamera.transform.position + direction);
        }

        private void UpdateOrdnanceDisplay()
        {
            ammoText.text = "ORD";
            PipperImage.sprite = PipperSprite;

            Bomb bomb = Aircraft.GetNextWeapon() as Bomb;
            if (bomb != null && bomb.TryGetImpactPoint(Aircraft.GetPointVelocity(bomb.ReleasePosition), out Vector3 impactPoint))
            {
                if (SetPipperPosition(impactPoint))
                    SetCcipLine(impactPoint);
                else
                    ccipLine.gameObject.SetActive(false);
            }
            else
            {
                Pipper.gameObject.SetActive(false);
                ccipLine.gameObject.SetActive(false);
            }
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