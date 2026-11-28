using UnityEngine;

namespace WarThunderClone
{
    [CreateAssetMenu(fileName = "F-15 Loadout", menuName = "WarThunderClone/Loadout/F-15")]
    internal sealed class F15AircraftLoadoutDefinition : AircraftLoadoutDefinition
    {
        private static readonly WeaponType[] WingSideSelections =
        {
            WeaponType.None,
            WeaponType.AIM_9L,
            WeaponType.AIM_9M
        };
        private static readonly WeaponType[] BombSelections =
        {
            WeaponType.None,
            WeaponType.Mk_82
        };
        private static readonly WeaponType[] CftSelections =
        {
            WeaponType.None,
            WeaponType.Mk_82,
            WeaponType.AIM_7M
        };

        [Header("Left Wing"), SerializeField] private WeaponType leftWingInboard = WeaponType.AIM_9M;
        internal WeaponType LeftWingInboard => leftWingInboard;
        [SerializeField] private WeaponType leftWingOutboard = WeaponType.AIM_9M;
        internal WeaponType LeftWingOutboard => leftWingOutboard;
        [SerializeField] private WeaponType leftWingBottom = WeaponType.Mk_82;
        internal WeaponType LeftWingBottom => leftWingBottom;

        [Header("Right Wing"), SerializeField] private WeaponType rightWingInboard = WeaponType.AIM_9M;
        internal WeaponType RightWingInboard => rightWingInboard;
        [SerializeField] private WeaponType rightWingOutboard = WeaponType.AIM_9M;
        internal WeaponType RightWingOutboard => rightWingOutboard;
        [SerializeField] private WeaponType rightWingBottom = WeaponType.Mk_82;
        internal WeaponType RightWingBottom => rightWingBottom;

        [Header("CFTs"), SerializeField] private WeaponType leftCft = WeaponType.Mk_82;
        internal WeaponType LeftCft => leftCft;
        [SerializeField] private WeaponType rightCft = WeaponType.Mk_82;
        internal WeaponType RightCft => rightCft;

        [Header("Belly"), SerializeField] private WeaponType belly = WeaponType.Mk_82;
        internal WeaponType Belly => belly;

        internal override AircraftType Aircraft => AircraftType.F_15;

        internal override void BuildUI(HangarScript hangarScript)
        {
            hangarScript.AddText("Left Wing Pylon");
            hangarScript.AddDropdown("Inboard Side Mount",
                                     WingSideSelections,
                                     leftWingInboard,
                                     value => leftWingInboard = value);
            hangarScript.AddDropdown("Outboard Side Mount",
                                     WingSideSelections,
                                     leftWingOutboard,
                                     value => leftWingOutboard = value);
            hangarScript.AddDropdown("Bottom Mount",
                                     BombSelections,
                                     leftWingBottom,
                                     value => leftWingBottom = value);

            hangarScript.AddText("Right Wing Pylon");
            hangarScript.AddDropdown("Inboard Side Mount",
                                     WingSideSelections,
                                     rightWingInboard,
                                     value => rightWingInboard = value);
            hangarScript.AddDropdown("Outboard Side Mount",
                                     WingSideSelections,
                                     rightWingOutboard,
                                     value => rightWingOutboard = value);
            hangarScript.AddDropdown("Bottom Mount",
                                     BombSelections,
                                     rightWingBottom,
                                     value => rightWingBottom = value);

            hangarScript.AddText("CFT Pylons");
            hangarScript.AddDropdown("Left CFT",
                                     CftSelections,
                                     leftCft,
                                     value => leftCft = value);
            hangarScript.AddDropdown("Right CFT",
                                     CftSelections,
                                     rightCft,
                                     value => rightCft = value);

            hangarScript.AddText("Belly Pylon");
            hangarScript.AddDropdown("Bottom Mount",
                                     BombSelections,
                                     belly,
                                     value => belly = value);
        }
    }
}