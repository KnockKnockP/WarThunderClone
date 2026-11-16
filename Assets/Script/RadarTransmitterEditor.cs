#if UNITY_EDITOR
using UnityEditor;

namespace WarThunderClone
{
    [CustomEditor(typeof(RadarTransmitter))]
    internal sealed class RadarTransmitterEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            RadarTransmitter transmitter = (RadarTransmitter)target;
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.DoubleField("Frequency (GHz)", transmitter.Frequency * 1e-9d);
                EditorGUILayout.EnumPopup("Frequency Band", transmitter.Band);
                EditorGUILayout.EnumPopup("Emission State", transmitter.IsEmitting ? transmitter.State : RadarEmissionState.Off);
            }
        }
    }
}
#endif