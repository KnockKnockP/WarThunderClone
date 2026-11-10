using UnityEngine;

namespace WarThunderClone
{
    internal abstract class WeaponScript : MonoBehaviour
    {
        [SerializeField] private WeaponType weaponType;

        internal Transform Owner;

        internal WeaponType Weapon => weaponType;

        internal abstract int Ammo { get; }

        internal abstract void FireWeaponStart();
        internal virtual void FireWeaponStop() { }
    }
}