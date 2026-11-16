using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Aim54CScript : WeaponScript
    {
        [SerializeField] private Rigidbody rigidbody = null;
        private bool _released;
        internal override int Ammo => _released ? 0 : 1;

        internal override void FireWeaponStart()
        {
            _released = true;
            rigidbody.isKinematic = false;
            rigidbody.useGravity = true;
        }
    }
}