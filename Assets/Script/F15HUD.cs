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

        private void Awake() => altitudeText.richText = true;

        protected override void UpdateDisplay()
        {
            string altitude = Mathf.RoundToInt(UnitConvertor.MetresToFeet(Aircraft.Altitude)).ToString();
            int largeDigitCount = Mathf.Max(0, altitude.Length - 3);

            speedText.text = Mathf.RoundToInt(UnitConvertor.MetresPerSecondToKnots(Aircraft.Speed)).ToString();
            altitudeText.text = $"{altitude[..largeDigitCount]}<size=75%>{altitude[largeDigitCount..]}</size>";
            aoaText.text = $"α {Aircraft.AoA:0.0}";
            machText.text = $"{Aircraft.Mach:#.000}";
            currentGText.text = $"{Aircraft.GForce:0.0} {Aircraft.MaximumNormalGForce:0.0}G";
        }
    }
}