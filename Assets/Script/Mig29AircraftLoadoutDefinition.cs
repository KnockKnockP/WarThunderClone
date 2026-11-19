using UnityEngine;

namespace WarThunderClone
{
    [CreateAssetMenu(fileName = "MiG-29 Loadout", menuName = "WarThunderClone/Loadout/MiG-29")]
    internal sealed class Mig29AircraftLoadoutDefinition : AircraftLoadoutDefinition
    {
        private static readonly WeaponType[] OuterPylonSelections =
        {
            WeaponType.None,
            WeaponType.R_73
        };
        private static readonly WeaponType[] InnerMiddlePylonSelections =
        {
            WeaponType.None,
            WeaponType.R_73,
            WeaponType.FAB_250
        };

        [Header("Left Wing"), SerializeField] private WeaponType leftOuterPylon = WeaponType.R_73;
        internal WeaponType LeftOuterPylon => leftOuterPylon;
        [SerializeField] private WeaponType leftMiddlePylon = WeaponType.R_73;
        internal WeaponType LeftMiddlePylon => leftMiddlePylon;
        [SerializeField] private WeaponType leftInnerPylon = WeaponType.R_73;
        internal WeaponType LeftInnerPylon => leftInnerPylon;

        [Header("Right Wing"), SerializeField] private WeaponType rightInnerPylon = WeaponType.R_73;
        internal WeaponType RightInnerPylon => rightInnerPylon;
        [SerializeField] private WeaponType rightMiddlePylon = WeaponType.R_73;
        internal WeaponType RightMiddlePylon => rightMiddlePylon;
        [SerializeField] private WeaponType rightOuterPylon = WeaponType.R_73;
        internal WeaponType RightOuterPylon => rightOuterPylon;

        internal override AircraftType Aircraft => AircraftType.MiG_29;

        internal override void BuildUI(HangarScript hangarScript)
        {
            hangarScript.AddText("Left Wing");
            hangarScript.AddDropdown("Outer Pylon",
                                     OuterPylonSelections,
                                     leftOuterPylon,
                                     value => leftOuterPylon = value);
            hangarScript.AddDropdown("Middle Pylon",
                                     InnerMiddlePylonSelections,
                                     leftMiddlePylon,
                                     value => leftMiddlePylon = value);
            hangarScript.AddDropdown("Inner Pylon",
                                     InnerMiddlePylonSelections,
                                     leftInnerPylon,
                                     value => leftInnerPylon = value);

            hangarScript.AddText("Right Wing");
            hangarScript.AddDropdown("Inner Pylon",
                                     InnerMiddlePylonSelections,
                                     rightInnerPylon,
                                     value => rightInnerPylon = value);
            hangarScript.AddDropdown("Middle Pylon",
                                     InnerMiddlePylonSelections,
                                     rightMiddlePylon,
                                     value => rightMiddlePylon = value);
            hangarScript.AddDropdown("Outer Pylon",
                                     OuterPylonSelections,
                                     rightOuterPylon,
                                     value => rightOuterPylon = value);
        }
    }
}