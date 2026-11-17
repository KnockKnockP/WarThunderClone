using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftControls : MonoBehaviour
    {
        internal Vector3 Stick { get; set; }
        internal float Throttle { get; private set; } = 1f;

        internal void SetThrottle(float throttle) => Throttle = Mathf.Clamp01(throttle);
    }
}