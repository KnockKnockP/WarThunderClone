using System;

namespace WarThunderClone
{
    internal static class UnitConvertor
    {
        internal static float MetresPerSecondToKnots(float metresPerSecond) => metresPerSecond * 1.94f;

        internal static float MetresPerSecondToKilometresPerHour(float metresPerSecond) => metresPerSecond * 3.6f;

        internal static float MetresToFeet(float metres) => metres * 3.28f;

        internal static float MetresToKilometres(float metres) => metres / 1000f;

        internal static float MetresToNauticalMiles(float metres) => metres / 1852f;

        internal static float NauticalMilesToMetres(float nauticalMiles) => nauticalMiles * 1852f;

        internal static double FromDecibels(double decibels) => Math.Pow(10d, decibels / 10d);

        internal static double ToDecibels(double ratio) => ratio > 0d ? 10d * Math.Log10(ratio) : double.NegativeInfinity;
    }
}