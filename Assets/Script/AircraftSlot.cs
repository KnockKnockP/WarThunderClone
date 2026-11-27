using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal struct AircraftSlot
    {
#pragma warning disable CS0649 // Unity deserialization populates these serialized fields.
        [SerializeField] private AircraftType aircraft;
        internal AircraftType Aircraft => aircraft;
        
        [SerializeField] private AircraftScript prefab;
        internal AircraftScript Prefab => prefab;
#pragma warning restore CS0649
    }
}