using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal struct PylonSlot
    {
#pragma warning disable CS0649 // Unity deserialization populates this serialized field.
        [SerializeField] private Transform mount;
#pragma warning restore CS0649
        internal Transform Mount => mount;
        
        [SerializeField] private WeaponScript prefab;
        internal WeaponScript Prefab
        {
            get => prefab;
            set => prefab = value;
        }
    }
}