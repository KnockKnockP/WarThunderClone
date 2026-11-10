using UnityEngine;

namespace WarThunderClone
{
    internal static class Atmosphere
    {
        private static float GetSpeedOfSound(float altitudeMetres) => Mathf.Max(295f, 340f - altitudeMetres * 0.0039f);
        
        internal static float GetMachNumber(float airspeedMetresPerSecond, float altitudeMetres) => airspeedMetresPerSecond / GetSpeedOfSound(altitudeMetres);
    }
}