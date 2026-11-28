using UnityEngine;

namespace WarThunderClone
{
    [CreateAssetMenu(fileName = "F-15 Loadout", menuName = "WarThunderClone/Loadout/F-15")]
    internal sealed class F15AircraftLoadoutDefinition : AircraftLoadoutDefinition
    {
        internal override AircraftType Aircraft => AircraftType.F_15;

        internal override void BuildUI(HangarScript hangarScript) {}
    }
}