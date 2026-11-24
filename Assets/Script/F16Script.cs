namespace WarThunderClone
{
    internal sealed class F16Script : AircraftScript
    {
        private static void ConfigureBombPylon(Pylon pylon, WeaponType selection)
        {
            const int weaponSlot = 0,
                      bottomBombSlot = 1,
                      leftBombSlot = 2,
                      rightBombSlot = 3;

            WeaponScript prefab = LoadoutManager.Instance.GetWeaponPrefab(selection);
            bool hasBombs = selection == WeaponType.Mk_82;
            pylon.SetLoadout(hasBombs ? null : prefab, weaponSlot);
            pylon.SetLoadout(hasBombs ? prefab : null, bottomBombSlot);
            pylon.SetLoadout(hasBombs ? prefab : null, leftBombSlot);
            pylon.SetLoadout(hasBombs ? prefab : null, rightBombSlot);
        }

        private void FixedUpdate()
        {
            UpdateTelemetry();
            UpdateFlightControls();
            aeroBody.Simulate();
        }

        protected override void ConfigureLoadout(AircraftLoadoutDefinition loadout)
        {
            const int leftWingtipIndex = 0,
                      leftOuterPylonIndex = 1,
                      leftMiddlePylonIndex = 2,
                      leftInnerPylonIndex = 3,
                      rightInnerPylonIndex = 4,
                      rightMiddlePylonIndex = 5,
                      rightOuterPylonIndex = 6,
                      rightWingtipIndex = 7,
                      weaponSlot = 0;

            if (loadout is not F16AircraftLoadoutDefinition f16Loadout)
                return;

            f16Loadout.ValidateLoadout();
            LoadoutManager manager = LoadoutManager.Instance;
            pylons[leftWingtipIndex].SetLoadout(manager.GetWeaponPrefab(f16Loadout.LeftWingtip), weaponSlot);
            pylons[leftOuterPylonIndex].SetLoadout(manager.GetWeaponPrefab(f16Loadout.LeftOuterPylon), weaponSlot);
            ConfigureBombPylon(pylons[leftMiddlePylonIndex], f16Loadout.LeftMiddlePylon);
            ConfigureBombPylon(pylons[leftInnerPylonIndex], f16Loadout.LeftInnerPylon);
            ConfigureBombPylon(pylons[rightInnerPylonIndex], f16Loadout.RightInnerPylon);
            ConfigureBombPylon(pylons[rightMiddlePylonIndex], f16Loadout.RightMiddlePylon);
            pylons[rightOuterPylonIndex].SetLoadout(manager.GetWeaponPrefab(f16Loadout.RightOuterPylon), weaponSlot);
            pylons[rightWingtipIndex].SetLoadout(manager.GetWeaponPrefab(f16Loadout.RightWingtip), weaponSlot);
        }
    }
}