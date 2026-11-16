using System;
using UnityEngine;

namespace WarThunderClone
{
    internal static class RadarMath
    {
        //J/K
        private const double BoltzmannConstant = 1.380649e-23;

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