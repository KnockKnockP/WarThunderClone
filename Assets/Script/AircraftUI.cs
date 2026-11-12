using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text telemetryText;
        [SerializeField] private AircraftHUD hud;

        internal void Initialize(AircraftScript aircraft)
        {
            if (hud != null)
                hud.Initialize(aircraft);
        }

        internal void SetData(AircraftScript aircraftScript, float throttle) => telemetryText.text =
$@"Speed: {UnitConvertor.MetresPerSecondToKnots(aircraftScript.Speed):0} kt
Mach: {aircraftScript.Mach:0.00}
Altitude: {UnitConvertor.MetresToFeet(aircraftScript.Altitude):0} ft

Weapon: {aircraftScript.SelectedWeapon}
Ammo: {aircraftScript.Ammo}

Engine: {Mathf.Clamp01(throttle) * 100f:0}%

G: {aircraftScript.GForce:0}G
Durability: {aircraftScript.CurrentHealth:0}
";
    }
}