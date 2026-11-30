using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Pylon : MonoBehaviour
    {
        [SerializeField] private PylonSlot[] slots = null;
        private Rigidbody _carrier;
        private Transform _owner;
        private PylonAttachment[] _attachments = Array.Empty<PylonAttachment>();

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

        internal void Initialize(Rigidbody carrier, Transform owner)
        {
            _carrier = carrier;
            _owner = owner;
            _attachments = new PylonAttachment[slots.Length];
            Reload();
        }

        internal void Reload()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                PylonSlot slot = slots[i];
                if (_attachments[i].Weapon != null || slot.Prefab == null)
                    continue;

                WeaponScript weaponScript = Instantiate(slot.Prefab, slot.Mount);
                Rigidbody body = weaponScript.GetComponent<Rigidbody>();
                _attachments[i] = new PylonAttachment
                {
                    Weapon = weaponScript,
                    Body = body,
                    LocalPosition = weaponScript.transform.localPosition,
                    LocalRotation = weaponScript.transform.localRotation,
                    Interpolation = body.interpolation
                };

                body.interpolation = RigidbodyInterpolation.None;
                body.isKinematic = true;

                weaponScript.Owner = _owner;
                ProjectileCollisions.IgnoreOwner(weaponScript.transform, _owner);
            }
        }

        internal bool HasAmmo() => _attachments.Any(attachment => attachment.Weapon != null && attachment.Weapon.Ammo > 0);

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
                bool hasAmmo = weapon != null && weapon.Ammo > 0, isSelectable = hasAmmo && weapon.Weapon != WeaponType.None;
                if (isSelectable && !weaponTypes.Contains(weapon.Weapon))
                    weaponTypes.Add(weapon.Weapon);
            }
        }

        internal int GetAmmo(WeaponType weaponType) => _attachments.Select(attachment => attachment.Weapon)
                                                                   .Where(weapon => weapon != null && weapon.Weapon == weaponType)
                                                                   .Sum(weapon => weapon.Ammo);

        internal WeaponScript GetNextWeapon(WeaponType weaponType) => (from attachment
                                                                       in _attachments
                                                                       select attachment.Weapon
                                                                       into weapon
                                                                       let matchesWeaponType = weapon != null && weapon.Weapon == weaponType
                                                                       where matchesWeaponType && weapon.Ammo > 0
                                                                       select weapon).FirstOrDefault();

        internal bool TryRelease(WeaponScript weapon)
        {
            int index = Array.FindIndex(_attachments, attachment => attachment.Weapon == weapon);
            SynchronizeAttachedBodies();
            if (!weapon.TryPrepareRelease())
                return false;

            weapon.transform.parent = null;

            PylonAttachment attachment = _attachments[index];
            Rigidbody rigidbody = attachment.Body;
            rigidbody.interpolation = attachment.Interpolation;
            _attachments[index] = default;

            rigidbody.isKinematic = false;
            rigidbody.linearVelocity = _carrier.GetPointVelocity(rigidbody.worldCenterOfMass);
            rigidbody.angularVelocity = _carrier.angularVelocity;

            GameManager.Instance.RegisterProjectile(weapon.transform, weapon.Owner);
            
            weapon.FireWeaponStart();
            return true;
        }
    }
}