using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class F15HUD : AircraftHUD
    {
        [Header("F-15"), SerializeField] private TMP_Text speedText = null;
        [SerializeField] private TMP_Text altitudeText = null,
                                          aoaText = null,
                                          machText = null,
                                          currentGText = null;

        [Header("Weapons"), SerializeField] private TMP_Text commandText = null;
        [SerializeField] private TMP_Text ammoText = null, modeText = null;
        [SerializeField] private RectTransform boresight = null, ccipLine = null;

        private void Awake() => altitudeText.richText = true;

        protected override void UpdateDisplay()
        {
            string altitude = Mathf.RoundToInt(UnitConvertor.MetresToFeet(Aircraft.Altitude)).ToString();
            int largeDigitCount = Mathf.Max(0, altitude.Length - 3);

            speedText.text = Mathf.RoundToInt(UnitConvertor.MetresPerSecondToKnots(Aircraft.Speed)).ToString();
            altitudeText.text = $"{altitude[..largeDigitCount]}<size=75%>{altitude[largeDigitCount..]}</size>";
            aoaText.text = $"Î± {Aircraft.AoA:0.0}";
            machText.text = $"{Aircraft.Mach:#.000}";
            currentGText.text = $"{Aircraft.GForce:0.0} {Aircraft.MaximumNormalGForce:0.0}G";

            UpdateWeaponMode();
        }

        private void UpdateWeaponMode()
        {
            commandText.gameObject.SetActive(false);
            ammoText.gameObject.SetActive(false);
            modeText.gameObject.SetActive(false);
            Pipper.gameObject.SetActive(false);
            ccipLine.gameObject.SetActive(false);

            if (Aircraft.SelectedWeapon == Gun.Weapon)
                UpdateGunMode();
            else if (Aircraft.SelectedWeapon == WeaponType.Mk_82)
                UpdateBombMode();
        }

        private void UpdateGunMode()
        {
            commandText.gameObject.SetActive(true);
            ammoText.gameObject.SetActive(true);
            ammoText.text = $"{Gun.Ammo}";

            modeText.text = "GUN SYSG";
            modeText.gameObject.SetActive(true);
            UpdateGunPipper();
        }

        private void UpdateBombMode()
        {
            commandText.gameObject.SetActive(true);
            modeText.text = "CDIP SYSG";
            modeText.gameObject.SetActive(true);

            if (UpdateBombPipper(out _))
                SetCcipLine(ccipLine,
                            Pipper.position,
                            boresight.position);
        }
    }
}