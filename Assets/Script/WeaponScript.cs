using UnityEngine;

namespace WarThunderClone
{
    internal abstract class WeaponScript : MonoBehaviour
    {
        internal Transform Owner { get; set; }
        
        [SerializeField] private WeaponType weaponType = WeaponType.None;
        internal WeaponType Weapon => weaponType;
        
        internal abstract int Ammo { get; }

        internal abstract void FireWeaponStart();

        internal virtual void FireWeaponStop() { }
    }
}