using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal struct AircraftSlot
    {
        [SerializeField] private AircraftType aircraft;
        internal AircraftType Aircraft => aircraft;
        
        [SerializeField] private AircraftScript prefab;
        internal AircraftScript Prefab => prefab;

        internal AircraftSlot(AircraftType aircraft, AircraftScript prefab)
        {
            this.aircraft = aircraft;
            this.prefab = prefab;
        }
    }
}