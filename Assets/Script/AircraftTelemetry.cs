using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftTelemetry : MonoBehaviour
    {
        [SerializeField] private TMP_Text telemetryText = null;

        internal void SetData(AircraftScript aircraftScript, float throttle)
        {
            int reloadSeconds = aircraftScript.ReloadSecondsRemaining;
            string reloadLine = reloadSeconds > 0 ? $"\nReloading: {reloadSeconds / 60}:{reloadSeconds % 60}" : string.Empty;

            telemetryText.text = $@"Speed: {UnitConvertor.MetresPerSecondToKnots(aircraftScript.Speed):0} kt
Mach: {aircraftScript.Mach:0.00}
Altitude: {UnitConvertor.MetresToFeet(aircraftScript.Altitude):0} ft

Weapon: {aircraftScript.SelectedWeapon}
Ammo: {aircraftScript.Ammo}{reloadLine}

Flare: {aircraftScript.FlareCount}
Chaff: {aircraftScript.ChaffCount}

Engine: {Mathf.Clamp01(throttle) * 100f:0}%

G: {aircraftScript.GForce:0}G
AoA: {aircraftScript.AoA:0}°

Durability: {aircraftScript.CurrentHealth:0}
";
        }
    }
}