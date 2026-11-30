using UnityEngine;

namespace WarThunderClone
{
    internal static class Atmosphere
    {
        private const float GasConstant = 287.05287f, SpecificHeatRatio = 1.4f;

        private static readonly float[] LayerHeights =
        {
            11000f,
            20000f,
            32000f,
            47000f,
            51000f,
            71000f,
            84852f
        };
        private static readonly float[] LapseRates =
        {
            -0.0065f,
            0f,
            0.001f,
            0.0028f,
            0f,
            -0.0028f,
            -0.002f
        };

        //AI
        internal static float GetDensityRatio(float altitudeMetres)
        {
            GetState(altitudeMetres,
                     out float temperature,
                     out float pressure);

            const float seaLevelAirDensity = 1.225f;
            return pressure / (GasConstant * temperature * seaLevelAirDensity);
        }

        //AI
        internal static float GetPressure(float altitudeMetres)
        {
            GetState(altitudeMetres,
                     out _,
                     out float pressure);
            return pressure;
        }

        //AI
        private static void GetState(float altitudeMetres,
                                     out float temperature,
                                     out float pressure)
        {
            float altitude = Mathf.Max(0f, altitudeMetres), baseHeight = 0f;

            const float seaLevelTemperatureKelvin = 288.15f;
            temperature = seaLevelTemperatureKelvin;

            const float seaLevelPressurePascals = 101325f;
            pressure = seaLevelPressurePascals;

            const float standardGravity = 9.80665f;
            for (int i = 0; i < LayerHeights.Length; i++)
            {
                float height = Mathf.Min(altitude, LayerHeights[i]) - baseHeight, lapse = LapseRates[i], nextTemperature = temperature + lapse * height;
                pressure *= lapse == 0f ? Mathf.Exp(-standardGravity * height / (GasConstant * temperature)) : Mathf.Pow(nextTemperature / temperature, -standardGravity / (GasConstant * lapse));
                temperature = nextTemperature;

                if (altitude <= LayerHeights[i])
                    return;

                baseHeight = LayerHeights[i];
            }

            pressure *= Mathf.Exp(-standardGravity * (altitude - baseHeight) / (GasConstant * temperature));
        }

        //AI
        internal static float GetIrTransmission(Vector3 origin,
                                                Vector3 target,
                                                float seaLevelExtinctionPerMetre)
        {
            const int samples = 8;

            float densityRatio = 0f;
            for (int i = 0; i < samples; i++)
                densityRatio += GetDensityRatio(Mathf.Lerp(origin.y,
                                                target.y,
                                                (i + 0.5f) / samples));

            float airColumnMetres = Vector3.Distance(origin, target) * densityRatio / samples;
            return Mathf.Exp(-seaLevelExtinctionPerMetre * airColumnMetres);
        }

        //AI
        internal static float GetMachNumber(float airspeedMetresPerSecond, float altitudeMetres) => airspeedMetresPerSecond / GetSpeedOfSound(altitudeMetres);

        //AI
        private static float GetSpeedOfSound(float altitudeMetres)
        {
            GetState(altitudeMetres,
                     out float temperature,
                     out _);

            return Mathf.Sqrt(GasConstant * temperature * SpecificHeatRatio);
        }
    }
}