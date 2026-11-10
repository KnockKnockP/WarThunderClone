using UnityEngine;

namespace WarThunderClone
{
    [CreateAssetMenu(fileName = "F-14 Loadout", menuName = "WarThunderClone/Loadout/F-14")]
    internal sealed class F14AircraftLoadoutDefinition : AircraftLoadoutDefinition
    {
        internal static readonly WeaponType[] OuterPylonSelections =
        {
            WeaponType.None,
            WeaponType.AIM_9L
        };
        
        public WeaponType leftOuterPylonSide = WeaponType.AIM_9L;
        public WeaponType leftOuterPylonBottom = WeaponType.AIM_9L;
        
        public WeaponType rightOuterPylonSide = WeaponType.AIM_9L;
        public WeaponType rightOuterPylonBottom = WeaponType.AIM_9L;

        internal override AircraftType Aircraft => AircraftType.F_14;

        internal override void Validate() {}
    }
}