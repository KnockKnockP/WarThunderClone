using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class F14HUD : AircraftHUD
    {
        [Header("F-14"), SerializeField] private TMP_Text ammoText = null;
        [SerializeField] private RectTransform ccipLine = null;
        [SerializeField] private Sprite boresightSprite = null, sttSprite = null;

        protected override void UpdateDisplay() => UpdateWeaponMode();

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
            bool hasSttRadar = radar != null && radar.Mode == RadarMode.Stt;
            if (!hasSttRadar || !radar.AcquiredReturn.HasValue)
                return;

            PipperImage.sprite = sttSprite;
            SetSttPipperPosition(radar.AcquiredReturn.Value.Position);
        }

        private void SetSttPipperPosition(Vector3 targetPosition)
        {
            Transform aircraftTransform = Aircraft.transform;
            Quaternion hudRotation = Quaternion.LookRotation(aircraftTransform.forward, Vector3.up);
            Vector3 direction = Quaternion.Inverse(hudRotation) * (targetPosition - aircraftTransform.position);
            if (direction.z <= 0f)
            {
                Pipper.gameObject.SetActive(false);
                return;
            }
            
            float focalLength = HudCamera.pixelHeight * HudCamera.projectionMatrix.m11 * 0.5f;
            Vector2 travel = (((RectTransform)Pipper.parent).rect.size - Pipper.rect.size) * 0.5f, limit = travel * (direction.z * HudScaleFactor / focalLength);
            direction.x = Mathf.Clamp(direction.x,
                                      -limit.x,
                                      limit.x);
            direction.y = Mathf.Clamp(direction.y,
                                      -limit.y,
                                      limit.y);

            SetPipperPosition(HudCamera.transform.position + hudRotation * direction);
        }

        private void UpdateOrdnanceMode()
        {
            ammoText.gameObject.SetActive(true);
            ammoText.text = "ORD";

            if (UpdateBombPipper(out Vector3 impactPoint))
                SetCcipLine(impactPoint);
        }

        private void SetCcipLine(Vector3 impactPoint)
        {
            ccipLine.anchoredPosition = Pipper.anchoredPosition;
            SetCcipLine(ccipLine, impactPoint);
            ccipLine.gameObject.SetActive(true);
        }
    }
}