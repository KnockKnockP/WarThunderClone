using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace WarThunderClone
{
    internal sealed class Aim9LScript : IrMissile {}

#if UNITY_EDITOR
    [CustomEditor(typeof(Aim9LScript))]
    internal sealed class Aim9LScriptEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            
            if (GUILayout.Button("Ignite Motor"))
                ((Aim9LScript)target).IgniteMotor();
        }
    }
#endif
}