using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Bomb : WeaponScript
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody;

        //internal bool Released { get; private set; }

        private bool _released;

        internal override int Ammo => _released ? 0 : 1;

        internal override void FireWeaponStart()
        {
            if (_released)
                return;

            _released = rigidbody.useGravity = true;
            rigidbody.isKinematic = false;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_released)
                Destroy(gameObject);
            
            Debug.Log("Mk-82 Fuze");
        }
    }
}