using UnityEngine;

namespace WarThunderClone
{
    [CreateAssetMenu(fileName = "F-16 Loadout", menuName = "WarThunderClone/Loadout/F-16")]
    internal sealed class F16AircraftLoadoutDefinition : AircraftLoadoutDefinition
    {
        private static readonly WeaponType[] PylonSelections =
        {
            WeaponType.None,
            WeaponType.AIM_9L
        };

        [Header("Left Wing"), SerializeField] private WeaponType leftWingtip = WeaponType.AIM_9L;
        internal WeaponType LeftWingtip => leftWingtip;
        [SerializeField] private WeaponType leftOuterPylon = WeaponType.AIM_9L;
        internal WeaponType LeftOuterPylon => leftOuterPylon;
        [SerializeField] private WeaponType leftMiddlePylon = WeaponType.AIM_9L;
        internal WeaponType LeftMiddlePylon => leftMiddlePylon;

        [Header("Right Wing"), SerializeField] private WeaponType rightMiddlePylon = WeaponType.AIM_9L;
        internal WeaponType RightMiddlePylon => rightMiddlePylon;
        [SerializeField] private WeaponType rightOuterPylon = WeaponType.AIM_9L;
        internal WeaponType RightOuterPylon => rightOuterPylon;
        [SerializeField] private WeaponType rightWingtip = WeaponType.AIM_9L;
        internal WeaponType RightWingtip => rightWingtip;

        internal override AircraftType Aircraft => AircraftType.F_16;

        internal void ValidateLoadout() {}

        internal override void BuildUI(HangarScript hangarScript)
        {
            ValidateLoadout();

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
                                     PylonSelections,
                                     leftMiddlePylon,
                                     value => leftMiddlePylon = value);

            hangarScript.AddText("Right Wing");
            hangarScript.AddDropdown("Middle Pylon",
                                     PylonSelections,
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