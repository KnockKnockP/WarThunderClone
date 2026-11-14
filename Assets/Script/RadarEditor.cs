#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace WarThunderClone
{
    [CustomEditor(typeof(Radar))]
    internal sealed class RadarEditor : Editor
    {
        private bool _showDiagnostics = true;

        private static string FormatPower(double power) => $"{power:E3} W ({UnitConvertor.ToDbm(power):F1} dBm)";

        private static void DrawDiagnostic(RadarDiagnostic diagnostic)
        {
            RadarReturn measurement = diagnostic.Return;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.ObjectField(diagnostic.Source, typeof(RadarReflectionSource), true);
                EditorGUILayout.LabelField("Result", diagnostic.RejectionReason == RadarRejectionReason.None ? "Detected" : diagnostic.RejectionReason.ToString());
                EditorGUILayout.LabelField("Range", $"{measurement.Range:F1} m");
                if (diagnostic.RejectionReason == RadarRejectionReason.OwnAircraft ||
                    diagnostic.RejectionReason == RadarRejectionReason.CoincidentPosition ||
                    diagnostic.RejectionReason == RadarRejectionReason.OutOfRange)
                    return;

                EditorGUILayout.LabelField("Beam angle", $"{diagnostic.Angle:F2} degrees");
                if (diagnostic.RejectionReason == RadarRejectionReason.OutsideBeam)
                    return;

                EditorGUILayout.LabelField("Directional RCS", $"{diagnostic.RadarCrossSection:F2} m^2");
                EditorGUILayout.LabelField("Range rate", $"{measurement.RangeRate:F1} m/s (+ receding)");
                EditorGUILayout.LabelField("Received power", FormatPower(measurement.ReceivedPower));
                EditorGUILayout.LabelField("SNR", $"{UnitConvertor.ToDecibels(measurement.SignalToNoiseRatio):F1} dB");
                EditorGUILayout.LabelField("Detection margin", $"{measurement.DetectionMarginDb:F1} dB");
                EditorGUILayout.LabelField("Observation time", $"{measurement.Timestamp:F3} s");
            }
        }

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

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            Radar radar = (Radar)target;
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("AWG-9 defaults and aircraft profiles include documented estimates and calibration. Pulse count models one observation; physics updates do not accumulate pulses.", MessageType.Info);
            if (GUILayout.Button("Evaluate beam") && radar.isActiveAndEnabled)
            {
                radar.Simulate();
                SceneView.RepaintAll();
            }

            EditorGUILayout.LabelField("Returns", radar.Returns.Count.ToString());
            EditorGUILayout.LabelField("Matched-filter noise", FormatPower(radar.NoisePower));
            _showDiagnostics = EditorGUILayout.Foldout(_showDiagnostics, "Source diagnostics");
            if (!_showDiagnostics)
                return;

            foreach (RadarDiagnostic diagnostic in radar.Diagnostics)
                DrawDiagnostic(diagnostic);
        }

        public override bool RequiresConstantRepaint() => Application.isPlaying;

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

            foreach (RadarDiagnostic diagnostic in radar.Diagnostics)
            {
                if (diagnostic.Source == null ||
                    diagnostic.RejectionReason == RadarRejectionReason.OwnAircraft ||
                    diagnostic.RejectionReason == RadarRejectionReason.CoincidentPosition)
                    continue;

                RadarReturn measurement = diagnostic.Return;
                using (new Handles.DrawingScope(diagnostic.RejectionReason == RadarRejectionReason.None ? Color.green : Color.yellow))
                {
                    Handles.DrawDottedLine(measurement.AntennaPosition,
                                           measurement.Position,
                                           5f);
                    Handles.Label(measurement.Position, $"{diagnostic.Source.name}: {diagnostic.RejectionReason}\n{measurement.Range * 0.001f:F2} km | {measurement.DetectionMarginDb:F1} dB margin");
                }
            }
        }
    }
}
#endif