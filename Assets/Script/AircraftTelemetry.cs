using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftTelemetry : MonoBehaviour
    {
        [SerializeField] private TMP_Text telemetryText = null;

        internal void SetData(AircraftScript aircraftScript, float throttle) => telemetryText.text =
$@"Speed: {UnitConvertor.MetresPerSecondToKnots(aircraftScript.Speed):0} kt
Mach: {aircraftScript.Mach:0.00}
Altitude: {UnitConvertor.MetresToFeet(aircraftScript.Altitude):0} ft

Weapon: {aircraftScript.SelectedWeapon}
Ammo: {aircraftScript.Ammo}

Engine: {Mathf.Clamp01(throttle) * 100f:0}%

G: {aircraftScript.GForce:0}G
AoA: {aircraftScript.AoA:0}°
Durability: {aircraftScript.CurrentHealth:0}
";
    }
}