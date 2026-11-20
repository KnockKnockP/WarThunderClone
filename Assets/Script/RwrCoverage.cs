using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal struct RwrCoverage
    {
        //degrees
        [Range(-180f, 180f), SerializeField] private float azimuthCenter;
        [Range(0f, 360f), SerializeField] private float azimuthWidth;
        [Range(0f, 90f), SerializeField] private float elevationLimit;

        internal RwrCoverage(float azimuthCenter,
                             float azimuthWidth,
                             float elevationLimit)
        {
            this.azimuthCenter = azimuthCenter;
            this.azimuthWidth = azimuthWidth;
            this.elevationLimit = elevationLimit;
        }

        internal bool Contains(float bearing, float elevation)
        {
            bool withinAzimuth = Mathf.Abs(Mathf.DeltaAngle(azimuthCenter, bearing)) <= azimuthWidth * 0.5f, withinElevation = Mathf.Abs(elevation) <= elevationLimit;
            return withinAzimuth && withinElevation;
        }
    }
}