using UnityEngine;

namespace WarThunderClone
{
    [CreateAssetMenu(fileName = "F-14 Loadout", menuName = "WarThunderClone/Loadout/F-14")]
    internal sealed class F14AircraftLoadoutDefinition : AircraftLoadoutDefinition
    {
        private static readonly WeaponType[] OuterPylonSelections =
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

        internal override void BuildUI(HangarScript hangarScript)
        {
            hangarScript.AddText("Left Outer Pylon");
            hangarScript.AddDropdown("Side Mount",
                                     OuterPylonSelections,
                                     leftOuterPylonSide, 
                                     value => leftOuterPylonSide = value);
            hangarScript.AddDropdown("Bottom Mount",
                                     OuterPylonSelections,
                                     leftOuterPylonBottom,
                                     value => leftOuterPylonBottom = value);

            hangarScript.AddText("Right Outer Pylon");
            hangarScript.AddDropdown("Side Mount",
                                     OuterPylonSelections,
                                     rightOuterPylonSide,
                                     value => rightOuterPylonSide = value);
            hangarScript.AddDropdown("Bottom Mount",
                                     OuterPylonSelections,
                                     rightOuterPylonBottom,
                                     value => rightOuterPylonBottom = value);
        }
    }
}