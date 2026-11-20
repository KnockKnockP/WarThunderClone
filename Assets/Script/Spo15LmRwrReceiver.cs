using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Spo15LmRwrReceiver : RwrReceiver
    {
        internal const int SignalSegmentCount = 15;

        internal static readonly float[] AzimuthBearings = { -135f, -90f, -50f, -30f, -10f, 10f, 30f, 50f, 90f, 135f };

        //s; representative values within the documented search and track memory intervals.
        [Header("SPO-15LM"), Min(0f), SerializeField] private float searchMemoryTime = 10f, trackMemoryTime = 3f;
        //dB; the elevation channels are less sensitive than the azimuth channels.
        [Min(0f), SerializeField] private float elevationSensitivityLossDb = 12f;

        internal RwrContact PrimaryThreat
        {
            get
            {
                RwrContact primary = null;
                foreach (RwrContact contact in Contacts)
                {
                    bool tracking = contact.Assessment.State != RwrThreatState.Search;
                    float memoryTime = tracking ? trackMemoryTime : searchMemoryTime;
                    if (Time.fixedTimeAsDouble - contact.LastReceptionTime > memoryTime)
                        continue;

                    if (primary != null)
                    {
                        bool primaryTracking = primary.Assessment.State != RwrThreatState.Search;
                        if (primaryTracking && !tracking)
                            continue;
                        if (tracking == primaryTracking && contact.ReceivedPower <= primary.ReceivedPower)
                            continue;
                    }
                    primary = contact;
                }
                return primary;
            }
        }

        internal static int GetAzimuthMask(float bearing)
        {
            // Nominal sector overlaps; antenna side lobes and power-dependent coverage are not simulated.
            float signedBearing = Mathf.DeltaAngle(0f, bearing), angle = Mathf.Abs(signedBearing);
            bool right = signedBearing >= 0f;
            if (angle <= 5f)
                return (1 << 4) | (1 << 5);
            if (angle >= 175f)
                return (1 << 0) | (1 << 9);

            int ten = right ? 5 : 4,
                thirty = right ? 6 : 3,
                fifty = right ? 7 : 2;
            if (angle <= 15f)
                return 1 << ten;
            if (angle <= 25f)
                return (1 << ten) | (1 << thirty);
            if (angle <= 35f)
                return 1 << thirty;
            if (angle <= 45f)
                return (1 << thirty) | (1 << fifty);
            if (angle < 80f)
                return 1 << fifty;
            // The LM's 90-degree indication represents overlapping front and rear reception.
            if (angle <= 100f)
                return (1 << fifty) | (1 << (right ? 8 : 1));
            return 1 << (right ? 9 : 0);
        }

        internal override float GetReportedBearing(float bearing)
        {
            float nearestBearing = 0f, smallestError = float.PositiveInfinity;
            int mask = GetAzimuthMask(bearing);
            for (int i = 0; i < AzimuthBearings.Length; i++)
            {
                float error = Mathf.Abs(Mathf.DeltaAngle(bearing, AzimuthBearings[i]));
                if ((mask & (1 << i)) == 0 || error >= smallestError)
                    continue;

                smallestError = error;
                nearestBearing = AzimuthBearings[i];
            }
            return Mathf.Repeat(nearestBearing, 360f);
        }

        private float GetPowerAboveThreshold(RwrContact contact) => (float)UnitConvertor.ToDecibels(contact.ReceivedPower) + 30f - MinimumReceivedPowerDbm;

        internal int GetSignalStrength(RwrContact contact) => Mathf.Clamp(Mathf.FloorToInt(GetPowerAboveThreshold(contact) / 2f),
                                                                          0,
                                                                          SignalSegmentCount);

        internal bool HasUpperIndication(RwrContact contact) => GetPowerAboveThreshold(contact) >= elevationSensitivityLossDb && contact.Direction.y > 0f;

        internal bool HasLowerIndication(RwrContact contact) => GetPowerAboveThreshold(contact) >= elevationSensitivityLossDb && contact.Direction.y < 0f;
    }
}