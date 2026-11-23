namespace WarThunderClone
{
    internal sealed class F14Script : AircraftScript
    {
        private static void ConfigureBellyPylon(Pylon pylon, WeaponType selection)
        {
            const int sparrowSlot = 0, phoenixSlot = 1;
            WeaponScript prefab = LoadoutManager.Instance.GetWeaponPrefab(selection);
            pylon.SetLoadout(selection == WeaponType.AIM_7M ? prefab : null, sparrowSlot);
            pylon.SetLoadout(selection == WeaponType.AIM_54C ? prefab : null, phoenixSlot);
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
                      rightOuterPylonIndex = 1,
                      bellyStation3Index = 2,
                      bellyStation4Index = 3,
                      bellyStation5Index = 4,
                      bellyStation6Index = 5,
                      sideSlot = 0,
                      primaryBottomSlot = 1,
                      secondaryBottomSlot = 2;

            if (loadout is not F14AircraftLoadoutDefinition f14Loadout)
                return;

            LoadoutManager manager = LoadoutManager.Instance;
            f14Loadout.ValidateLoadout();
            pylons[leftOuterPylonIndex].SetLoadout(manager.GetWeaponPrefab(f14Loadout.LeftOuterPylonSide), sideSlot);
            pylons[rightOuterPylonIndex].SetLoadout(manager.GetWeaponPrefab(f14Loadout.RightOuterPylonSide), sideSlot);

            WeaponScript mk82 = manager.GetWeaponPrefab(WeaponType.Mk_82);
            if (f14Loadout.LeftOuterPylonBottom == WeaponType.Mk_82)
            {
                pylons[leftOuterPylonIndex].SetLoadout(mk82, primaryBottomSlot);
                pylons[leftOuterPylonIndex].SetLoadout(mk82, secondaryBottomSlot);
            } else
                pylons[leftOuterPylonIndex].SetLoadout(manager.GetWeaponPrefab(f14Loadout.LeftOuterPylonBottom), primaryBottomSlot);
            if (f14Loadout.RightOuterPylonBottom == WeaponType.Mk_82)
            {
                pylons[rightOuterPylonIndex].SetLoadout(mk82, primaryBottomSlot);
                pylons[rightOuterPylonIndex].SetLoadout(mk82, secondaryBottomSlot);
            } else
                pylons[rightOuterPylonIndex].SetLoadout(manager.GetWeaponPrefab(f14Loadout.RightOuterPylonBottom), primaryBottomSlot);

            ConfigureBellyPylon(pylons[bellyStation3Index], f14Loadout.BellyStation3);
            ConfigureBellyPylon(pylons[bellyStation4Index], f14Loadout.BellyStation4);
            ConfigureBellyPylon(pylons[bellyStation5Index], f14Loadout.BellyStation5);
            ConfigureBellyPylon(pylons[bellyStation6Index], f14Loadout.BellyStation6);
        }
    }
}