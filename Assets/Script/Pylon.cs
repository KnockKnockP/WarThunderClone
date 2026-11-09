using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace WarThunderClone
{
    internal sealed class Pylon : MonoBehaviour
    {
        [Serializable]
        private struct Slot
        {
            public Transform mount;
            public WeaponScript prefab;
        }

        [SerializeField] private Slot[] slots;

        private Rigidbody _aircraft;
        private readonly List<WeaponScript> _weapons = new();
        
        //For testing
        private void Awake() => Initialize(null);
        
        internal void Initialize(Rigidbody aircraft)
        {
            _aircraft = aircraft;

            foreach (Slot slot in slots)
                _weapons.Add(Instantiate(slot.prefab, slot.mount));
        }

        internal void TryDetach(WeaponType weaponType)
        {
            //Deferring collision ignore for now
            
            for (int i = 0; i < _weapons.Count; i++)
            {
                WeaponScript weapon = _weapons[i];
                if (weapon == null || weapon.Weapon != weaponType)
                    continue;
                
                weapon.transform.parent = null;
                
                Rigidbody rigidbody = weapon.GetComponent<Rigidbody>();
                rigidbody.isKinematic = false;

                if (_aircraft != null)
                {
                    rigidbody.linearVelocity = _aircraft.linearVelocity;
                    rigidbody.angularVelocity = _aircraft.angularVelocity;
                }

                _weapons.RemoveAt(i);
                
                weapon.FireWeaponStart();
                return;
            }
        }
    }
    
#if UNITY_EDITOR
    [CustomEditor(typeof(Pylon))]
    internal sealed class PylonEditor : Editor
    {
        [Header("Editor"), SerializeField] private WeaponType weaponType;
        
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            
            if (GUILayout.Button("Launch"))
                ((Pylon)target).TryDetach(weaponType);
        }
    }
#endif
}