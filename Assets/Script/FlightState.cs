using UnityEngine;

namespace WarThunderClone
{
    internal struct FlightState
    {
        internal Vector3 Position;
        internal Quaternion Rotation;
        internal Vector3 Velocity;
        internal Vector3 AngularVelocity;
        internal float Throttle;
    }
}