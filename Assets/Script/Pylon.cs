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

        private struct Attachment
        {
            public Rigidbody Body;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
            public RigidbodyInterpolation Interpolation;
        }

        [SerializeField] private Slot[] slots;

        private Rigidbody _aircraft;
        private readonly List<WeaponScript> _weapons = new();
        private readonly Dictionary<WeaponScript, Attachment> _attachments = new();

        private void FixedUpdate() => SynchronizeAttachedBodies();

        private void LateUpdate() => SynchronizeAttachedBodies();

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

        //internal void SetLoadout(params WeaponScript[] prefabs)
        //{
        //    for (int i = 0; i < slots.Length; ++i)
        //        slots[i].prefab = prefabs[i];
        //}

        internal void SetLoadout(WeaponScript prefab, int index) => slots[index].prefab = prefab;

        internal void Initialize(Rigidbody aircraft, Transform owner = null)
        {
            _aircraft = aircraft;

            foreach (Slot slot in slots)
            {
                if (slot.prefab == null)
                    continue;

                WeaponScript weaponScript = Instantiate(slot.prefab, slot.mount);
                _weapons.Add(weaponScript);

                Rigidbody body = weaponScript.GetComponent<Rigidbody>();
                _attachments.Add(weaponScript, new Attachment
                {
                    Body = body,
                    LocalPosition = weaponScript.transform.localPosition,
                    LocalRotation = weaponScript.transform.localRotation,
                    Interpolation = body.interpolation
                });

                body.interpolation = RigidbodyInterpolation.None;
                body.isKinematic = true;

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

        internal void SynchronizeAttachedBodies()
        {
            foreach (WeaponScript weapon in _weapons)
            {
                if (weapon == null)
                    continue;

                Attachment attachment = _attachments[weapon];
                weapon.transform.SetLocalPositionAndRotation(attachment.LocalPosition, attachment.LocalRotation);
                attachment.Body.position = weapon.transform.position;
                attachment.Body.rotation = weapon.transform.rotation;
                attachment.Body.PublishTransform();
            }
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

        internal WeaponScript GetNextWeapon(WeaponType weaponType)
        {
            foreach (WeaponScript weapon in _weapons)
                if (weapon != null &&
                    weapon.Weapon == weaponType &&
                    weapon.Ammo > 0)
                    return weapon;

            return null;
        }

        internal bool TryDetach(WeaponType weaponType)
        {
            WeaponScript weapon = GetNextWeapon(weaponType);
            if (weapon == null)
                return false;

            SynchronizeAttachedBodies();
            weapon.transform.parent = null;

            Attachment attachment = _attachments[weapon];
            Rigidbody rigidbody = attachment.Body;
            rigidbody.interpolation = attachment.Interpolation;
            _attachments.Remove(weapon);

            rigidbody.isKinematic = false;
            if (_aircraft != null)
            {
                rigidbody.linearVelocity = _aircraft.GetPointVelocity(rigidbody.worldCenterOfMass);
                rigidbody.angularVelocity = _aircraft.angularVelocity;
            }

            _weapons.Remove(weapon);

            IgnoreOwnerCollisions(weapon);
            GameManager.Instance.RegisterPlayerProjectile(weapon.transform, weapon.Owner);
            weapon.FireWeaponStart();
            return true;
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