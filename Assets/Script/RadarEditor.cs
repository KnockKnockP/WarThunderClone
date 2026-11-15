#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace WarThunderClone
{
    [CustomEditor(typeof(Radar))]
    internal sealed class RadarEditor : Editor
    {
        private static void DrawCone(Vector3 origin,
                                     Quaternion rotation,
                                     float fullAngle,
                                     float range,
                                     Color color)
        {
            Vector3 forward = rotation * Vector3.forward;
            float halfAngle = fullAngle * 0.5f * Mathf.Deg2Rad, radius = range * Mathf.Sin(halfAngle);
            Vector3 center = origin + forward * (range * Mathf.Cos(halfAngle));
            using (new Handles.DrawingScope(color))
            {
                Handles.DrawWireDisc(center, forward, radius);
                for (int i = 0; i < 4; i++)
                {
                    float angle = i * Mathf.PI * 0.5f;
                    Vector3 edge = center + rotation * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                    Handles.DrawLine(origin, edge);
                }
            }
        }

        private static void DrawFieldOfRegard(Vector3 origin,
                                              Quaternion rotation,
                                              float foR,
                                              float minimumElevation,
                                              float maximumElevation,
                                              float range)
        {
            float halfAzimuth = foR * 0.5f;
            Vector3 up = rotation * Vector3.up, start = rotation * RadarMath.GetGimbalDirection(new Vector2(-halfAzimuth, 0f));
            using (new Handles.DrawingScope(Color.gray))
                for (int i = 0; i < 2; i++)
                {
                    float azimuth = i == 0 ? -halfAzimuth : halfAzimuth, elevation = i == 0 ? minimumElevation : maximumElevation;
                    Quaternion azimuthRotation = rotation * RadarMath.GetGimbalRotation(new Vector2(azimuth, 0f));
                    Vector3 lower = rotation * RadarMath.GetGimbalDirection(new Vector2(azimuth, minimumElevation)), upper = rotation * RadarMath.GetGimbalDirection(new Vector2(azimuth, maximumElevation));
                    Handles.DrawWireArc(origin,
                                        azimuthRotation * Vector3.left,
                                        lower,
                                        maximumElevation - minimumElevation,
                                        range);
                    Handles.DrawWireArc(origin + up * (range * Mathf.Sin(elevation * Mathf.Deg2Rad)),
                                        up,
                                        start,
                                        foR,
                                        range * Mathf.Cos(elevation * Mathf.Deg2Rad));
                    Handles.DrawLine(origin, origin + lower * range);
                    Handles.DrawLine(origin, origin + upper * range);
                }
        }

        private void OnSceneGUI()
        {
            Radar radar = (Radar)target;
            SerializedProperty antenna = serializedObject.FindProperty("_transform");
            Transform mount = antenna.objectReferenceValue as Transform;
            if (mount == null)
                return;

            float range = serializedObject.FindProperty("maximumRange").floatValue,
                  fov = serializedObject.FindProperty("fov").floatValue,
                  foR = serializedObject.FindProperty("foR").floatValue,
                  minimumElevation = serializedObject.FindProperty("minimumElevation").floatValue,
                  maximumElevation = serializedObject.FindProperty("maximumElevation").floatValue;
            DrawCone(mount.position,
                     radar.AntennaRotation,
                     fov,
                     range,
                     Color.cyan);
            DrawFieldOfRegard(mount.position,
                              mount.rotation,
                              foR,
                              minimumElevation,
                              maximumElevation,
                              range);
        }
    }
}
#endif