using UnityEngine;

namespace WarThunderClone
{
    internal static class GimbalMath
    {
        //AI
        internal static Vector2 GetAngles(Vector3 direction)
        {
            float horizontal = new Vector2(direction.x, direction.z).magnitude;
            return new Vector2(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, Mathf.Atan2(direction.y, horizontal) * Mathf.Rad2Deg);
        }

        //AI
        internal static Quaternion GetRotation(Vector2 angles) => Quaternion.Euler(-angles.y,
                                                                                   angles.x,
                                                                                   0f);

        //AI
        internal static void RotateAzimuth(Transform pivot,
                                           float azimuth,
                                           float maximumDegreesDelta) => pivot.localRotation = Quaternion.RotateTowards(pivot.localRotation,
                                                                                                                        GetRotation(new Vector2(azimuth, 0f)),
                                                                                                                        maximumDegreesDelta);

        //AI
        internal static void RotateElevation(Transform pivot,
                                             float elevation,
                                             float maximumDegreesDelta) => pivot.localRotation = Quaternion.RotateTowards(pivot.localRotation,
                                                                                                                          GetRotation(new Vector2(0f, elevation)),
                                                                                                                          maximumDegreesDelta);
    }
}