using UnityEngine;

namespace WarThunderClone
{
    internal readonly struct AiTargetObservation
    {
        internal Vector3 Position { get; }
        internal RadarReturn? RadarReturn { get; }

        internal AiTargetObservation(Vector3 position, RadarReturn? radarReturn)
        {
            Position = position;
            RadarReturn = radarReturn;
        }
    }
}