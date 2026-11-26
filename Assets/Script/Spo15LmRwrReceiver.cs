using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Spo15LmRwrReceiver : RwrReceiver
    {
        private const float ForwardIndicatorBearing = 10f,
                            InnerForwardIndicatorBearing = 30f,
                            OuterForwardIndicatorBearing = 50f,
                            SideIndicatorBearing = 90f,
                            AftIndicatorBearing = 135f;

        private static readonly float[] AzimuthBearings =
        {
            -AftIndicatorBearing,
            -SideIndicatorBearing,
            -OuterForwardIndicatorBearing,
            -InnerForwardIndicatorBearing,
            -ForwardIndicatorBearing,
            ForwardIndicatorBearing,
            InnerForwardIndicatorBearing,
            OuterForwardIndicatorBearing,
            SideIndicatorBearing,
            AftIndicatorBearing
        };

        [Header("Dependencies"), SerializeField] private RadarTransmitter onboardRadar = null;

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

            const float forwardOverlapLimit = 5f;
            if (angle <= forwardOverlapLimit)
                return indicatorAngle == ForwardIndicatorBearing;

            const float aftOverlapStart = 175f;
            if (angle >= aftOverlapStart)
                return indicatorAngle == AftIndicatorBearing;

            if (Mathf.Sign(signedBearing) != Mathf.Sign(indicatorBearing))
                return false;

            const float aftSectorStart = 100f;
            return indicatorAngle switch
            {
                ForwardIndicatorBearing => angle <= 25f,
                InnerForwardIndicatorBearing => angle is > 15f and <= 45f,
                OuterForwardIndicatorBearing => angle is > 35f and <= aftSectorStart,
                SideIndicatorBearing => angle is >= 80f and <= aftSectorStart,
                AftIndicatorBearing => angle > aftSectorStart,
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

        protected override bool CanReceive(Vector3 localDirection) => localDirection.z <= 0f ||
                                                                      onboardRadar == null ||
                                                                      !onboardRadar.IsEmitting;

        private float GetPowerAboveThreshold(RwrContact contact) => (float)UnitConvertor.ToDecibels(contact.ReceivedPower / MinimumReceivedPower);

        internal int GetSignalStrength(RwrContact contact)
        {
            const int signalSegmentCount = 15;
            const float decibelsPerSegment = 2f;
            return Mathf.Clamp(Mathf.FloorToInt(GetPowerAboveThreshold(contact) / decibelsPerSegment),
                               0,
                               signalSegmentCount);
        }

        internal bool HasUpperIndication(RwrContact contact) => GetPowerAboveThreshold(contact) >= elevationSensitivityLossDb && contact.Direction.y > 0f;

        internal bool HasLowerIndication(RwrContact contact) => GetPowerAboveThreshold(contact) >= elevationSensitivityLossDb && contact.Direction.y < 0f;
    }
}