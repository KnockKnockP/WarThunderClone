using UnityEngine;

namespace WarThunderClone
{
    [CreateAssetMenu(fileName = "F-16 Loadout", menuName = "WarThunderClone/Loadout/F-16")]
    internal sealed class F16AircraftLoadoutDefinition : AircraftLoadoutDefinition
    {
        private static readonly WeaponType[] PylonSelections =
        {
            WeaponType.None,
            WeaponType.AIM_9L,
            WeaponType.AIM_9M
        };
        private static readonly WeaponType[] MiddlePylonSelections =
        {
            WeaponType.None,
            WeaponType.AIM_9L,
            WeaponType.AIM_9M,
            WeaponType.Mk_82,
            WeaponType.AGM_88C
        };
        private static readonly WeaponType[] InnerPylonSelections =
        {
            WeaponType.None,
            WeaponType.Mk_82,
            WeaponType.AGM_88C
        };

        [Header("Left Wing"), SerializeField] private WeaponType leftWingtip = WeaponType.AIM_9M;
        internal WeaponType LeftWingtip => leftWingtip;
        [SerializeField] private WeaponType leftOuterPylon = WeaponType.AIM_9M;
        internal WeaponType LeftOuterPylon => leftOuterPylon;
        [SerializeField] private WeaponType leftMiddlePylon = WeaponType.AGM_88C;
        internal WeaponType LeftMiddlePylon => leftMiddlePylon;
        [SerializeField] private WeaponType leftInnerPylon = WeaponType.AGM_88C;
        internal WeaponType LeftInnerPylon => leftInnerPylon;

        [Header("Right Wing"), SerializeField] private WeaponType rightInnerPylon = WeaponType.AGM_88C;
        internal WeaponType RightInnerPylon => rightInnerPylon;
        [SerializeField] private WeaponType rightMiddlePylon = WeaponType.AGM_88C;
        internal WeaponType RightMiddlePylon => rightMiddlePylon;
        [SerializeField] private WeaponType rightOuterPylon = WeaponType.AIM_9M;
        internal WeaponType RightOuterPylon => rightOuterPylon;
        [SerializeField] private WeaponType rightWingtip = WeaponType.AIM_9M;
        internal WeaponType RightWingtip => rightWingtip;

        internal override AircraftType Aircraft => AircraftType.F_16;

        internal override void BuildUI(HangarScript hangarScript)
        {
            hangarScript.AddText("Left Wing");
            hangarScript.AddDropdown("Wingtip",
                                     PylonSelections,
                                     leftWingtip,
                                     value => leftWingtip = value);
            hangarScript.AddDropdown("Outer Pylon",
                                     PylonSelections,
                                     leftOuterPylon,
                                     value => leftOuterPylon = value);
            hangarScript.AddDropdown("Middle Pylon",
                                     MiddlePylonSelections,
                                     leftMiddlePylon,
                                     value => leftMiddlePylon = value);
            hangarScript.AddDropdown("Inner Pylon",
                                     InnerPylonSelections,
                                     leftInnerPylon,
                                     value => leftInnerPylon = value);

            hangarScript.AddText("Right Wing");
            hangarScript.AddDropdown("Inner Pylon",
                                     InnerPylonSelections,
                                     rightInnerPylon,
                                     value => rightInnerPylon = value);
            hangarScript.AddDropdown("Middle Pylon",
                                     MiddlePylonSelections,
                                     rightMiddlePylon,
                                     value => rightMiddlePylon = value);
            hangarScript.AddDropdown("Outer Pylon",
                                     PylonSelections,
                                     rightOuterPylon,
                                     value => rightOuterPylon = value);
            hangarScript.AddDropdown("Wingtip",
                                     PylonSelections,
                                     rightWingtip,
                                     value => rightWingtip = value);
        }
    }
}