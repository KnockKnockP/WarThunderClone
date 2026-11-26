using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Mig29HUD : AircraftHUD
    {
        [Header("MiG-29"), SerializeField] private TMP_Text speedText = null;
        [SerializeField] private TMP_Text altitudeText = null;
        [SerializeField] private RectTransform speedLine = null, speedArrow = null, attitudeIndicator = null;

        [Header("Gun"), SerializeField] private GameObject ammoBox = null;
        [SerializeField] private TMP_Text ammoText = null;

        [Header("Ordnance"), SerializeField] private TMP_Text weaponIndicator = null;
        [SerializeField] private GameObject puskRazreshon = null;
        [SerializeField] private RectTransform ccipLine = null, steeringCircle = null;

        protected override void UpdateDisplay()
        {
            UpdateTelemetry();
            UpdateSpeedArrow();
            UpdateAttitudeIndicator();
            UpdateWeaponMode();
            UpdateSteeringCircle();
        }

        private void UpdateTelemetry()
        {
            speedText.text = Mathf.RoundToInt(UnitConvertor.MetresPerSecondToKilometresPerHour(Aircraft.Speed)).ToString();
            altitudeText.text = Mathf.RoundToInt(Aircraft.Altitude).ToString();
        }

        private void UpdateSpeedArrow()
        {

            const float speedChangeDeadZone = 3f;
            float direction = Mathf.Abs(Aircraft.SpeedChangeRate) <= speedChangeDeadZone ? 0f : Mathf.Sign(Aircraft.SpeedChangeRate);
            speedArrow.anchoredPosition = new Vector2(direction * speedLine.rect.width * 0.5f, speedArrow.anchoredPosition.y);
        }

        private void UpdateAttitudeIndicator()
        {
            Vector3 forward = Aircraft.transform.forward, levelUp = Vector3.ProjectOnPlane(Vector3.up, forward);
            if (levelUp.sqrMagnitude < 0.000001f)
                return;

            float bank = Vector3.SignedAngle(levelUp,
                                             Aircraft.transform.up,
                                             forward);
            attitudeIndicator.localRotation = Quaternion.AngleAxis(bank, Vector3.forward);
        }

        private void UpdateWeaponMode()
        {
            ammoBox.SetActive(false);
            weaponIndicator.gameObject.SetActive(false);
            puskRazreshon.SetActive(false);
            Pipper.gameObject.SetActive(false);
            ccipLine.gameObject.SetActive(false);
            steeringCircle.gameObject.SetActive(false);
            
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

            const int ammoDisplaySteps = 4;
            ammoText.text = Mathf.Clamp(Gun.AmmoCapacity > 0 ? Mathf.CeilToInt(Gun.Ammo * (float)ammoDisplaySteps / Gun.AmmoCapacity) : 0,
                                        0,
                                        ammoDisplaySteps).ToString();
        }

        private void UpdateMissileMode()
        {
            weaponIndicator.gameObject.SetActive(true);
            weaponIndicator.text = Aircraft.SelectedWeapon == WeaponType.R_27ER ? "27ЭР" : "73";

            WeaponScript weapon = Aircraft.GetNextWeapon();
            bool infraredReady = weapon is IrMissile { Launched: false } infraredMissile && infraredMissile.Seeker.HasIrSource,
                 radarReady = weapon is R27ERScript { Launched: false } &&
                              Aircraft.Radar.Mode == RadarMode.Stt &&
                              Aircraft.Radar.TryGetLaunchReturn(out _);
            puskRazreshon.SetActive(infraredReady || radarReady);
        }

        private void UpdateBombMode()
        {
            weaponIndicator.gameObject.SetActive(true);
            weaponIndicator.text = "АБ";

            if (!UpdateBombPipper(out Vector3 impactPoint))
                return;

            SetCcipLine(ccipLine, impactPoint);
            ccipLine.gameObject.SetActive(true);
        }

        private void UpdateSteeringCircle()
        {
            AircraftRadar radar = Aircraft.Radar;
            bool showRadarSteering = Aircraft.SelectedWeapon != Gun.Weapon && radar.Mode == RadarMode.Stt;
            if (!showRadarSteering || radar.AcquiredReturn is not {} track)
                return;
            
            Vector3 direction = Aircraft.transform.InverseTransformDirection(track.Position - Aircraft.transform.position);
            Vector2 angles = RadarMath.GetGimbalAngles(direction), travel = ((RectTransform)steeringCircle.parent).rect.size * 0.5f;
            steeringCircle.anchoredPosition = Vector2.Scale(Vector2.ClampMagnitude(angles / radar.FoR, 1f), travel);
            steeringCircle.gameObject.SetActive(true);
        }
    }
}