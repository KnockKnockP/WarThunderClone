using System;
using UnityEngine;

namespace WarThunderClone
{
    internal static class RadarMath
    {
        //J/K
        private const double BoltzmannConstant = 1.380649e-23;

        // IEEE radar bands, in Hz; each upper boundary belongs to the next band.
        internal static RadarBand GetFrequencyBand(double frequency) => frequency switch
        {
            >= 3e6 and < 30e6 => RadarBand.Hf,
            >= 30e6 and < 300e6 => RadarBand.Vhf,
            >= 300e6 and < 1e9 => RadarBand.Uhf,
            >= 1e9 and < 2e9 => RadarBand.L,
            >= 2e9 and < 4e9 => RadarBand.S,
            >= 4e9 and < 8e9 => RadarBand.C,
            >= 8e9 and < 12e9 => RadarBand.X,
            >= 12e9 and < 18e9 => RadarBand.Ku,
            >= 18e9 and < 27e9 => RadarBand.K,
            >= 27e9 and < 40e9 => RadarBand.Ka,
            >= 40e9 and < 75e9 => RadarBand.V,
            >= 75e9 and < 110e9 => RadarBand.W,
            _ => RadarBand.Unknown
        };

        internal static Quaternion GetGimbalRotation(Vector2 angles) => Quaternion.Euler(-angles.y,
                                                                                         angles.x,
                                                                                         0f);


        internal static Vector2 GetGimbalAngles(Vector3 direction)
        {
            float horizontal = new Vector2(direction.x, direction.z).magnitude;
            return new Vector2(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, Mathf.Atan2(direction.y, horizontal) * Mathf.Rad2Deg);
        }

        internal static double GetBeamGain(double angle, double fov) => Math.Exp(-4d * Math.Log(2d) * angle * angle / (fov * fov));

        internal static double GetReceivedPower(double transmitPower,
                                                double transmitGain,
                                                double receiveGain,
                                                double wavelength,
                                                double rcs,
                                                double transmitRange,
                                                double receiveRange,
                                                double loss)
        {
            const double fourPi = 4d * Math.PI;
            double transmitRangeSquared = transmitRange * transmitRange, receiveRangeSquared = receiveRange * receiveRange;
            return transmitPower *
                   transmitGain * receiveGain *
                   wavelength * wavelength *
                   rcs / (fourPi * fourPi * fourPi *
                          transmitRangeSquared * receiveRangeSquared *
                          loss);
        }

        internal static double GetNoisePower(double noiseTemperature, double pulseDuration) => BoltzmannConstant * noiseTemperature / pulseDuration;

        internal static double GetSignalToNoiseRatio(double receivedPower,
                                                     double noisePower,
                                                     int pulseCount) => receivedPower / noisePower * pulseCount;
    }
}