using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Mig29Script : AircraftScript
    {
        private const float HighMachThreshold = 0.85f;

        protected override float MinimumG
        {
            get
            {
                const float highMachMinimumG = -1.5f, lowMachMinimumG = -2.5f;
                return Mathf.Max(aeroBody.MinimumG, aeroBody.Mach > HighMachThreshold ? highMachMinimumG : lowMachMinimumG);
            }
        }
        protected override float MaximumG
        {
            get
            {
                const float highMachMaximumG = 7f, lowMachMaximumG = 9f;
                return Mathf.Min(aeroBody.MaximumG, aeroBody.Mach > HighMachThreshold ? highMachMaximumG : lowMachMaximumG);
            }
        }

        private static void ConfigureInnerPylon(Pylon pylon, WeaponType selection)
        {
            WeaponScript prefab = LoadoutManager.Instance.GetWeaponPrefab(selection);
            if (selection == WeaponType.FAB_250)
            {
                const int firstBombSlot = 1, secondBombSlot = 2;
                pylon.SetLoadout(prefab, firstBombSlot);
                pylon.SetLoadout(prefab, secondBombSlot);
            }
            else
            {
                const int weaponSlot = 0;
                pylon.SetLoadout(prefab, weaponSlot);
            }
        }

        private void FixedUpdate()
        {
            UpdateTelemetry();
            UpdateFlightControls();
            aeroBody.Simulate();
        }

        protected override void ConfigureLoadout(AircraftLoadoutDefinition loadout)
        {
            const int leftOuterPylonIndex = 0,
                      leftMiddlePylonIndex = 1,
                      leftInnerPylonIndex = 2,
                      rightInnerPylonIndex = 3,
                      rightMiddlePylonIndex = 4,
                      rightOuterPylonIndex = 5,
                      weaponSlot = 0;

            if (loadout is not Mig29AircraftLoadoutDefinition mig29Loadout)
                return;

            LoadoutManager manager = LoadoutManager.Instance;
            pylons[leftOuterPylonIndex].SetLoadout(manager.GetWeaponPrefab(mig29Loadout.LeftOuterPylon), weaponSlot);
            pylons[leftMiddlePylonIndex].SetLoadout(manager.GetWeaponPrefab(mig29Loadout.LeftMiddlePylon), weaponSlot);
            ConfigureInnerPylon(pylons[leftInnerPylonIndex], mig29Loadout.LeftInnerPylon);
            ConfigureInnerPylon(pylons[rightInnerPylonIndex], mig29Loadout.RightInnerPylon);
            pylons[rightMiddlePylonIndex].SetLoadout(manager.GetWeaponPrefab(mig29Loadout.RightMiddlePylon), weaponSlot);
            pylons[rightOuterPylonIndex].SetLoadout(manager.GetWeaponPrefab(mig29Loadout.RightOuterPylon), weaponSlot);
        }
    }
}