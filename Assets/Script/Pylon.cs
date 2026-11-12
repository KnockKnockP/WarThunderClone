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
            public WeaponScript Weapon;
            public Rigidbody Body;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
            public RigidbodyInterpolation Interpolation;
        }

        [SerializeField] private Slot[] slots;

        private Rigidbody _aircraft;
        private readonly List<Attachment> _attachments = new();

        private void FixedUpdate() => SynchronizeAttachedBodies();

        private void LateUpdate() => SynchronizeAttachedBodies();

        internal void SetLoadout(WeaponScript prefab, int index) => slots[index].prefab = prefab;

        internal void Initialize(Rigidbody aircraft, Transform owner = null)
        {
            _aircraft = aircraft;

            foreach (Slot slot in slots)
            {
                if (slot.prefab == null)
                    continue;

                WeaponScript weaponScript = Instantiate(slot.prefab, slot.mount);
                Rigidbody body = weaponScript.GetComponent<Rigidbody>();
                _attachments.Add(new Attachment
                {
                    Weapon = weaponScript,
                    Body = body,
                    LocalPosition = weaponScript.transform.localPosition,
                    LocalRotation = weaponScript.transform.localRotation,
                    Interpolation = body.interpolation
                });

                body.interpolation = RigidbodyInterpolation.None;
                body.isKinematic = true;

                weaponScript.Owner = owner != null ? owner : _aircraft.transform;
                ProjectileCollisions.IgnoreOwner(weaponScript.transform, weaponScript.Owner);
            }
        }

        internal void RefreshOwnerCollisions()
        {
            foreach (Attachment attachment in _attachments)
                if (attachment.Weapon != null)
                    ProjectileCollisions.IgnoreOwner(attachment.Weapon.transform, attachment.Weapon.Owner);
        }

        internal void SynchronizeAttachedBodies()
        {
            foreach (Attachment attachment in _attachments)
            {
                WeaponScript weapon = attachment.Weapon;
                if (weapon == null)
                    continue;

                weapon.transform.SetLocalPositionAndRotation(attachment.LocalPosition, attachment.LocalRotation);
                attachment.Body.position = weapon.transform.position;
                attachment.Body.rotation = weapon.transform.rotation;
                attachment.Body.PublishTransform();
            }
        }

        internal void GetWeaponTypes(List<WeaponType> weaponTypes)
        {
            foreach (Attachment attachment in _attachments)
            {
                WeaponScript weapon = attachment.Weapon;
                if (weapon != null &&
                    weapon.Ammo > 0 &&
                    weapon.Weapon != WeaponType.None &&
                    !weaponTypes.Contains(weapon.Weapon))
                    weaponTypes.Add(weapon.Weapon);
            }
        }

        internal int GetAmmo(WeaponType weaponType)
        {
            int ammo = 0;
            foreach (Attachment attachment in _attachments)
            {
                WeaponScript weapon = attachment.Weapon;
                if (weapon != null && weapon.Weapon == weaponType)
                    ammo += weapon.Ammo;
            }

            return ammo;
        }

        internal WeaponScript GetNextWeapon(WeaponType weaponType)
        {
            foreach (Attachment attachment in _attachments)
            {
                WeaponScript weapon = attachment.Weapon;
                if (weapon != null &&
                    weapon.Weapon == weaponType &&
                    weapon.Ammo > 0)
                    return weapon;
            }

            return null;
        }

        internal bool TryRelease(WeaponScript weapon)
        {
            if (weapon == null || weapon.Ammo <= 0)
                return false;

            int index = _attachments.FindIndex(attachment => attachment.Weapon == weapon);
            if (index < 0)
                return false;

            SynchronizeAttachedBodies();
            weapon.transform.parent = null;

            Attachment attachment = _attachments[index];
            Rigidbody rigidbody = attachment.Body;
            rigidbody.interpolation = attachment.Interpolation;
            _attachments.RemoveAt(index);

            rigidbody.isKinematic = false;
            rigidbody.linearVelocity = _aircraft.GetPointVelocity(rigidbody.worldCenterOfMass);
            rigidbody.angularVelocity = _aircraft.angularVelocity;

            GameManager.Instance.RegisterProjectile(weapon.transform, weapon.Owner);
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

            using (new EditorGUI.DisabledScope(!Application.isPlaying))
                if (GUILayout.Button("Release"))
                {
                    Pylon pylon = (Pylon)target;
                    pylon.TryRelease(pylon.GetNextWeapon(_weaponType));
                }
        }
    }
#endif
}