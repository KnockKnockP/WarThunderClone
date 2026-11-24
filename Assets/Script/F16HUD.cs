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

        private void LateUpdate()
        {
            if (Aircraft == null)
                return;

            speedText.text = Mathf.RoundToInt(UnitConvertor.MetresPerSecondToKnots(Aircraft.Speed)).ToString();
            altitudeText.text = Mathf.RoundToInt(UnitConvertor.MetresToFeet(Aircraft.Altitude)).ToString();

            machText.text = $"{Aircraft.Mach:F2}";

            currentGText.text = $"{Aircraft.GForce:F2}";
            maximumGText.text = $"{Aircraft.MaximumNormalGForce:F2}";
        }
    }
}