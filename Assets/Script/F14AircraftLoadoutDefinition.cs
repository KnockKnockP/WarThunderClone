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
        private static readonly WeaponType[] OuterPylonBottomSelections =
        {
            WeaponType.None,
            WeaponType.AIM_9L,
            WeaponType.AIM_7M,
            WeaponType.Mk_82
        };

        [SerializeField] private WeaponType leftOuterPylonSide = WeaponType.AIM_9L;
        internal WeaponType LeftOuterPylonSide => leftOuterPylonSide;
        [SerializeField] private WeaponType leftOuterPylonBottom = WeaponType.AIM_9L;
        internal WeaponType LeftOuterPylonBottom => leftOuterPylonBottom;

        [SerializeField] private WeaponType rightOuterPylonSide = WeaponType.AIM_9L;
        internal WeaponType RightOuterPylonSide => rightOuterPylonSide;
        [SerializeField] private WeaponType rightOuterPylonBottom = WeaponType.AIM_9L;
        internal WeaponType RightOuterPylonBottom => rightOuterPylonBottom;

        internal override AircraftType Aircraft => AircraftType.F_14;

        internal override void BuildUI(HangarScript hangarScript)
        {
            hangarScript.AddText("Left Outer Pylon");
            hangarScript.AddDropdown("Side Mount",
                                     OuterPylonSelections,
                                     leftOuterPylonSide,
                                     value => leftOuterPylonSide = value);
            hangarScript.AddDropdown("Bottom Mount",
                                     OuterPylonBottomSelections,
                                     leftOuterPylonBottom,
                                     value => leftOuterPylonBottom = value);

            hangarScript.AddText("Right Outer Pylon");
            hangarScript.AddDropdown("Side Mount",
                                     OuterPylonSelections,
                                     rightOuterPylonSide,
                                     value => rightOuterPylonSide = value);
            hangarScript.AddDropdown("Bottom Mount",
                                     OuterPylonBottomSelections,
                                     rightOuterPylonBottom,
                                     value => rightOuterPylonBottom = value);
        }
    }
}