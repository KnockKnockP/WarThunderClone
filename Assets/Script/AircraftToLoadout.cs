using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal sealed class AircraftToLoadout
    {
        [SerializeField] private AircraftType aircraft = AircraftType.F_14;
        internal AircraftType Aircraft => aircraft;

        [SerializeField] private AircraftLoadoutDefinition loadout = null;
        internal AircraftLoadoutDefinition Loadout => loadout;
    }
}