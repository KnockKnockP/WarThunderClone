using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal struct RwrCoverage
    {
        //degrees, clockwise from the nose
        [Range(-180f, 180f), SerializeField] private float azimuthCenter;
        //degrees, full horizontal span
        [Range(0f, 360f), SerializeField] private float azimuthWidth;
        //degrees above and below the aircraft's horizontal plane
        [Range(0f, 90f), SerializeField] private float elevationLimit;

        internal RwrCoverage(float azimuthCenter,
                             float azimuthWidth,
                             float elevationLimit)
        {
            this.azimuthCenter = azimuthCenter;
            this.azimuthWidth = azimuthWidth;
            this.elevationLimit = elevationLimit;
        }

        internal bool Contains(float bearing, float elevation) => Mathf.Abs(Mathf.DeltaAngle(azimuthCenter, bearing)) <= azimuthWidth * 0.5f && Mathf.Abs(elevation) <= elevationLimit;
    }
}