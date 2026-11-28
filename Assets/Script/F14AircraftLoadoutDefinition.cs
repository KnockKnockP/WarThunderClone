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
            WeaponType.AIM_54C,
            WeaponType.Mk_82
        };
        private static readonly WeaponType[] BellyPylonSelections =
        {
            WeaponType.None,
            WeaponType.AIM_7M,
            WeaponType.AIM_54C
        };

        [Header("Left Outer"), SerializeField] private WeaponType leftOuterPylonSide = WeaponType.AIM_9L;
        internal WeaponType LeftOuterPylonSide => leftOuterPylonSide;
        [SerializeField] private WeaponType leftOuterPylonBottom = WeaponType.AIM_54C;
        internal WeaponType LeftOuterPylonBottom => leftOuterPylonBottom;

        [Header("Right Outer"), SerializeField] private WeaponType rightOuterPylonSide = WeaponType.AIM_9L;
        internal WeaponType RightOuterPylonSide => rightOuterPylonSide;
        [SerializeField] private WeaponType rightOuterPylonBottom = WeaponType.AIM_54C;
        internal WeaponType RightOuterPylonBottom => rightOuterPylonBottom;

        [Header("Belly"), SerializeField] private WeaponType bellyStation3 = WeaponType.AIM_54C;
        internal WeaponType BellyStation3 => bellyStation3;
        [SerializeField] private WeaponType bellyStation4 = WeaponType.AIM_54C;
        internal WeaponType BellyStation4 => bellyStation4;
        [SerializeField] private WeaponType bellyStation5 = WeaponType.AIM_54C;
        internal WeaponType BellyStation5 => bellyStation5;
        [SerializeField] private WeaponType bellyStation6 = WeaponType.AIM_54C;
        internal WeaponType BellyStation6 => bellyStation6;
        private bool HasAim54 => leftOuterPylonBottom == WeaponType.AIM_54C ||
                                 rightOuterPylonBottom == WeaponType.AIM_54C ||
                                 bellyStation3 == WeaponType.AIM_54C ||
                                 bellyStation4 == WeaponType.AIM_54C ||
                                 bellyStation5 == WeaponType.AIM_54C ||
                                 bellyStation6 == WeaponType.AIM_54C;

        internal override AircraftType Aircraft => AircraftType.F_14;

        private void OnValidate() => ValidateLoadout();

        internal void ValidateLoadout(WeaponType selection = WeaponType.None)
        {
            bool hasForwardBellySparrow = bellyStation3 == WeaponType.AIM_7M,
                 hasRearBellySparrow = bellyStation5 == WeaponType.AIM_7M || bellyStation6 == WeaponType.AIM_7M,
                 shouldClearPhoenix = selection == WeaponType.AIM_7M && (hasForwardBellySparrow || hasRearBellySparrow);
            if (shouldClearPhoenix)
            {
                ClearWeapon(ref leftOuterPylonBottom, WeaponType.AIM_54C);
                ClearWeapon(ref rightOuterPylonBottom, WeaponType.AIM_54C);
                ClearWeapon(ref bellyStation3, WeaponType.AIM_54C);
                ClearWeapon(ref bellyStation4, WeaponType.AIM_54C);
                ClearWeapon(ref bellyStation5, WeaponType.AIM_54C);
                ClearWeapon(ref bellyStation6, WeaponType.AIM_54C);
                return;
            }

            if (!HasAim54)
                return;

            ClearWeapon(ref bellyStation3, WeaponType.AIM_7M);
            ClearWeapon(ref bellyStation5, WeaponType.AIM_7M);
            ClearWeapon(ref bellyStation6, WeaponType.AIM_7M);
        }

        internal override void BuildUI(HangarScript hangarScript)
        {
            ValidateLoadout();

            hangarScript.AddText("Left Outer Pylon");
            hangarScript.AddDropdown("Side Mount",
                                     OuterPylonSelections,
                                     leftOuterPylonSide,
                                     value => SetLoadout(out leftOuterPylonSide,
                                                         value,
                                                         hangarScript));
            hangarScript.AddDropdown("Bottom Mount",
                                     OuterPylonBottomSelections,
                                     leftOuterPylonBottom,
                                     value => SetLoadout(out leftOuterPylonBottom,
                                                         value,
                                                         hangarScript));

            hangarScript.AddText("Right Outer Pylon");
            hangarScript.AddDropdown("Side Mount",
                                     OuterPylonSelections,
                                     rightOuterPylonSide,
                                     value => SetLoadout(out rightOuterPylonSide,
                                                         value,
                                                         hangarScript));
            hangarScript.AddDropdown("Bottom Mount",
                                     OuterPylonBottomSelections,
                                     rightOuterPylonBottom,
                                     value => SetLoadout(out rightOuterPylonBottom,
                                                         value,
                                                         hangarScript));

            hangarScript.AddText("Belly Stations");
            hangarScript.AddDropdown("Station 3",
                                     BellyPylonSelections,
                                     bellyStation3,
                                     value => SetLoadout(out bellyStation3,
                                                         value,
                                                         hangarScript));
            hangarScript.AddDropdown("Station 4",
                                     BellyPylonSelections,
                                     bellyStation4,
                                     value => SetLoadout(out bellyStation4,
                                                         value,
                                                         hangarScript));
            hangarScript.AddDropdown("Station 5",
                                     BellyPylonSelections,
                                     bellyStation5,
                                     value => SetLoadout(out bellyStation5,
                                                         value,
                                                         hangarScript));
            hangarScript.AddDropdown("Station 6",
                                     BellyPylonSelections,
                                     bellyStation6,
                                     value => SetLoadout(out bellyStation6,
                                                         value,
                                                         hangarScript));
        }

        private void SetLoadout(out WeaponType station,
                                WeaponType selection,
                                HangarScript hangarScript)
        {
            station = selection;
            ValidateLoadout(selection);
            hangarScript.RefreshLoadoutUI();
        }
    }
}