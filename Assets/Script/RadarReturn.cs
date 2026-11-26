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
        internal Quaternion AntennaRotation { private get; set; }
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
        internal double SignalToNoiseRatio { private get; set; }
        //dB
        internal double DetectionMarginDb { private get; set; }
        //m
        internal Vector3 Position => AntennaPosition + Direction * Range;

        internal Vector3 PredictPosition(Vector3 velocity,
                                         float elapsed,
                                         float memoryTime = float.PositiveInfinity) => Position + velocity * Mathf.Clamp(elapsed,
                                                                                                                         0f,
                                                                                                                         memoryTime);

        internal RadarReturn WithReplacedSource(RadarReflectionSource previous, RadarReflectionSource replacement)
        {
            RadarReturn radarReturn = this;
            if (radarReturn.Source == previous)
                radarReturn.Source = replacement;
            
            return radarReturn;
        }
    }
}