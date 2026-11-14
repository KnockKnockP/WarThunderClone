using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace WarThunderClone
{
    internal sealed class Pylon : MonoBehaviour
    {
        [SerializeField] private PylonSlot[] slots = null;
        private Rigidbody _aircraft;
        private readonly List<PylonAttachment> _attachments = new();

        private void FixedUpdate() => SynchronizeAttachedBodies();

        private void LateUpdate() => SynchronizeAttachedBodies();

        internal void SynchronizeAttachedBodies()
        {
            foreach (PylonAttachment attachment in _attachments)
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

        internal void SetLoadout(WeaponScript prefab, int index) => slots[index].Prefab = prefab;

        internal void Initialize(Rigidbody aircraft, Transform owner = null)
        {
            _aircraft = aircraft;

            foreach (PylonSlot slot in slots)
            {
                if (slot.Prefab == null)
                    continue;

                WeaponScript weaponScript = Instantiate(slot.Prefab, slot.Mount);
                Rigidbody body = weaponScript.GetComponent<Rigidbody>();
                _attachments.Add(new PylonAttachment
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
            foreach (PylonAttachment attachment in _attachments)
                if (attachment.Weapon != null)
                    ProjectileCollisions.IgnoreOwner(attachment.Weapon.transform, attachment.Weapon.Owner);
        }

        internal void GetWeaponTypes(List<WeaponType> weaponTypes)
        {
            foreach (PylonAttachment attachment in _attachments)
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
            foreach (PylonAttachment attachment in _attachments)
            {
                WeaponScript weapon = attachment.Weapon;
                if (weapon != null && weapon.Weapon == weaponType)
                    ammo += weapon.Ammo;
            }

            return ammo;
        }

        internal WeaponScript GetNextWeapon(WeaponType weaponType)
        {
            foreach (PylonAttachment attachment in _attachments)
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

            PylonAttachment attachment = _attachments[index];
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
#if UNITY_EDITOR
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
#endif
    }
#endif
}