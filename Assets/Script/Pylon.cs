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
        
        internal void SetLoadout(params WeaponScript[] prefabs)
        {
            for (int i = 0; i < slots.Length; ++i)
                slots[i].prefab = prefabs[i];
        }

        internal void Initialize(Rigidbody aircraft, Transform owner = null)
        {
            _aircraft = aircraft;

            foreach (Slot slot in slots)
            {
                if (slot.prefab == null)
                    continue;

                WeaponScript weaponScript = Instantiate(slot.prefab, slot.mount);
                _weapons.Add(weaponScript);

                weaponScript.Owner = owner != null ? owner : _aircraft.transform;
                IgnoreOwnerCollisions(weaponScript);
            }
        }

        internal void RefreshOwnerCollisions()
        {
            foreach (WeaponScript weapon in _weapons)
                if (weapon != null)
                    IgnoreOwnerCollisions(weapon);
        }

        internal void GetWeaponTypes(List<WeaponType> weaponTypes)
        {
            foreach (WeaponScript weapon in _weapons)
                if (weapon != null &&
                    weapon.Ammo > 0 &&
                    weapon.Weapon != WeaponType.None &&
                    !weaponTypes.Contains(weapon.Weapon))
                    weaponTypes.Add(weapon.Weapon);
        }

        internal int GetAmmo(WeaponType weaponType)
        {
            int ammo = 0;
            foreach (WeaponScript weapon in _weapons)
                if (weapon != null && weapon.Weapon == weaponType)
                    ammo += weapon.Ammo;

            return Math.Min(ammo, int.MaxValue);
        }

        internal bool TryDetach(WeaponType weaponType)
        {
            for (int i = 0; i < _weapons.Count; i++)
            {
                WeaponScript weapon = _weapons[i];
                if (weapon == null ||
                    weapon.Weapon != weaponType ||
                    weapon.Ammo <= 0)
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
                GameManager.Instance.RegisterPlayerProjectile(weapon.transform, weapon.Owner);
                weapon.FireWeaponStart();
                return true;
            }

            return false;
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