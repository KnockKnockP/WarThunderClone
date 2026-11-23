using System;
using UnityEngine;

namespace WarThunderClone
{
    internal static class RadarMath
    {
        internal static RadarBand GetFrequencyBand(double frequency) => frequency switch
        {
            >= 3_000_000d and < 30_000_000d => RadarBand.Hf,
            >= 30_000_000d and < 300_000_000d => RadarBand.Vhf,
            >= 300_000_000d and < 1_000_000_000d => RadarBand.Uhf,
            >= 1_000_000_000d and < 2_000_000_000d => RadarBand.L,
            >= 2_000_000_000d and < 4_000_000_000d => RadarBand.S,
            >= 4_000_000_000d and < 8_000_000_000d => RadarBand.C,
            >= 8_000_000_000d and < 12_000_000_000d => RadarBand.X,
            >= 12_000_000_000d and < 18_000_000_000d => RadarBand.Ku,
            >= 18_000_000_000d and < 27_000_000_000d => RadarBand.K,
            >= 27_000_000_000d and < 40_000_000_000d => RadarBand.Ka,
            >= 40_000_000_000d and < 75_000_000_000d => RadarBand.V,
            >= 75_000_000_000d and < 110_000_000_000d => RadarBand.W,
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

        internal static double GetBeamGain(double angle, double fov)
        {
            const double fullWidthHalfMaximumScale = 4d;
            return Math.Exp(-fullWidthHalfMaximumScale * Math.Log(2d) * angle * angle / (fov * fov));
        }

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

        internal static double GetDirectReceivedPower(double transmitPower,
                                                      double transmitGain,
                                                      double receiveGain,
                                                      double wavelength,
                                                      double range)
        {
            const double fourPi = 4d * Math.PI;
            double propagation = wavelength / (fourPi * range);
            return transmitPower * transmitGain * receiveGain * propagation * propagation;
        }

        internal static double GetNoisePower(double noiseTemperature, double pulseDuration)
        {
            const double boltzmannConstant = 1.380649e-23;
            return boltzmannConstant * noiseTemperature / pulseDuration;
        }

        internal static double GetSignalToNoiseRatio(double receivedPower,
                                                     double noisePower,
                                                     int pulseCount) => receivedPower / noisePower * pulseCount;
    }
}