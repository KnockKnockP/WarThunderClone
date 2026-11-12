namespace WarThunderClone
{
    internal static class UnitConvertor
    {
        internal static float MetresPerSecondToKnots(float metresPerSecond) => metresPerSecond * 1.94f;

        internal static float MetresPerSecondToKilometresPerHour(float metresPerSecond) => metresPerSecond * 3.6f;

        internal static float MetresToFeet(float metres) => metres * 3.28f;
    }
}