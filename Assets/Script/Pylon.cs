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
        
        private static void IgnoreOwnerCollisions(WeaponScript weapon)
        {
            Collider[] weaponColliders = weapon.GetComponentsInChildren<Collider>(), ownerColliders = weapon.Owner.GetComponentsInChildren<Collider>();
            foreach (Collider weaponCollider in weaponColliders)
            {
                foreach (Collider ownerCollider in ownerColliders)
                {
                    if (ownerCollider.transform.IsChildOf(weapon.transform))
                        continue;

                    Physics.IgnoreCollision(weaponCollider,
                                            ownerCollider,
                                            true);
                }
            }
        }
        
        internal void Initialize(Rigidbody aircraft)
        {
            _aircraft = aircraft;

            foreach (Slot slot in slots)
            {
                if (slot.prefab == null)
                    continue;

                WeaponScript weaponScript = Instantiate(slot.prefab, slot.mount);
                _weapons.Add(weaponScript);

                weaponScript.Owner = _aircraft.transform;
                IgnoreOwnerCollisions(weaponScript);
            }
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
                    rigidbody.linearVelocity = _aircraft.GetPointVelocity(rigidbody.worldCenterOfMass);
                    rigidbody.angularVelocity = _aircraft.angularVelocity;
                }

                _weapons.RemoveAt(i);
                
                IgnoreOwnerCollisions(weapon);
                weapon.FireWeaponStart();
                return;
            }
        }
    }
    
#if UNITY_EDITOR
    [CustomEditor(typeof(Pylon))]
    internal sealed class PylonEditor : Editor
    {
        private WeaponType _weaponType = WeaponType.AIM_9L;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            _weaponType = (WeaponType)EditorGUILayout.EnumPopup("Weapon Type", _weaponType);

            if (GUILayout.Button("Launch"))
                ((Pylon)target).TryDetach(_weaponType);
        }
    }
#endif
}