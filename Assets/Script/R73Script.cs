using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace WarThunderClone
{
    internal sealed class R73Script : IrMissile {}

#if UNITY_EDITOR
    [CustomEditor(typeof(R73Script))]
    internal sealed class R73ScriptEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            if (GUILayout.Button("Launch"))
                ((R73Script)target).Launch();
        }
    }
#endif
}