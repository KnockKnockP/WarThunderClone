using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Spo15LmRwrReceiver : RwrReceiver
    {
        private const int SignalSegmentCount = 15;
        private static readonly float[] AzimuthBearings =
        {
            -135f,
            -90f,
            -50f,
            -30f,
            -10f,
            10f,
            30f,
            50f,
            90f,
            135f
        };

        [Header("SPO-15LM"), Min(0f), SerializeField] private float searchMemoryTime = 10f;
        [SerializeField, Min(0f)] private float trackMemoryTime = 3f,
        //dB
                                                elevationSensitivityLossDb = 12f;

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

        internal static bool IsAzimuthIndicatorLit(float bearing, int indicatorIndex)
        {
            float signedBearing = Mathf.DeltaAngle(0f, bearing),
                  angle = Mathf.Abs(signedBearing),
                  indicatorBearing = AzimuthBearings[indicatorIndex],
                  indicatorAngle = Mathf.Abs(indicatorBearing);
            
            if (angle <= 5f)
                return indicatorAngle == 10f;
            
            if (angle >= 175f)
                return indicatorAngle == 135f;

            if (Mathf.Sign(signedBearing) != Mathf.Sign(indicatorBearing))
                return false;

            return indicatorAngle switch
            {
                10f => angle <= 25f,
                30f => angle is > 15f and <= 45f,
                50f => angle is > 35f and <= 100f,
                90f => angle is >= 80f and <= 100f,
                135f => angle > 100f,
                _ => false
            };
        }

        internal override float GetReportedBearing(float bearing)
        {
            float nearestBearing = 0f, smallestError = float.PositiveInfinity;
            for (int i = 0; i < AzimuthBearings.Length; i++)
            {
                float error = Mathf.Abs(Mathf.DeltaAngle(bearing, AzimuthBearings[i]));
                if (!IsAzimuthIndicatorLit(bearing, i) || error >= smallestError)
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