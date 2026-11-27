using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal struct PylonSlot
    {
        [SerializeField] private Transform mount;
        internal Transform Mount => mount;
        
        [SerializeField] private WeaponScript prefab;
        internal WeaponScript Prefab
        {
            get => prefab;
            set => prefab = value;
        }
    }
}