using UnityEngine;

namespace WarThunderClone
{
    internal struct FlightState
    {
        internal Vector3 Position { get; set; }
        internal Quaternion Rotation { get; set; }
        internal Vector3 Velocity { get; set; }
        internal Vector3 AngularVelocity { get; set; }
        internal float Throttle { get; set; }
        internal Vector3 Stick { get; set; }
    }
}