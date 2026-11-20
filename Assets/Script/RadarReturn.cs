using UnityEngine;

namespace WarThunderClone
{
    internal struct RadarReturn
    {
        internal RadarReflectionSource Source { get; set; }
        //s
        internal double Timestamp { get; set; }
        //m
        internal Vector3 AntennaPosition { get; set; }
        internal Quaternion AntennaRotation { get; set; }
        internal Vector3 Direction { get; set; }
        //m
        internal float Range { get; set; }
        //m/s
        internal float RangeRate { get; set; }
        //m/s
        internal float RadialVelocity { get; set; }
        //W
        internal double ReceivedPower { get; set; }
        //Linear ratio
        internal double SignalToNoiseRatio { get; set; }
        //dB
        internal double DetectionMarginDb { get; set; }
        //m
        internal Vector3 Position => AntennaPosition + Direction * Range;

        internal RadarReturn WithReplacedSource(RadarReflectionSource previous, RadarReflectionSource replacement)
        {
            RadarReturn radarReturn = this;
            if (radarReturn.Source == previous)
                radarReturn.Source = replacement;
            
            return radarReturn;
        }
    }
}