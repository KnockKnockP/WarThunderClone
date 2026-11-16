using UnityEngine;

namespace WarThunderClone
{
    [DisallowMultipleComponent]
    internal abstract class RwrReceiver : MonoBehaviour
    {
        protected abstract RwrCoverage Coverage { get; }

        //Bearing is clockwise from the nose, [0, 360). Elevation is positive above the aircraft.
        //This tests receiver coverage only; illumination, signal strength and obstruction are separate reception tests.
        internal bool TryGetDirection(Vector3 emitterPosition,
                                      out float bearing,
                                      out float elevation)
        {
            bearing = 0f;
            elevation = 0f;
            if (!isActiveAndEnabled)
                return false;

            Vector3 direction = transform.InverseTransformDirection(emitterPosition - transform.position);
            if (direction.sqrMagnitude == 0f)
                return false;

            Vector2 angles = RadarMath.GetGimbalAngles(direction);
            bearing = Mathf.Repeat(angles.x, 360f);
            elevation = angles.y;
            return Coverage.Contains(bearing, elevation);
        }
    }
}