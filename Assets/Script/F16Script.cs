namespace WarThunderClone
{
    internal sealed class F16Script : AircraftScript
    {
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
                      rightMiddlePylonIndex = 3,
                      rightOuterPylonIndex = 4,
                      rightWingtipIndex = 5,
                      weaponSlot = 0;

            if (loadout is not F16AircraftLoadoutDefinition f16Loadout)
                return;

            f16Loadout.ValidateLoadout();
            LoadoutManager manager = LoadoutManager.Instance;
            pylons[leftWingtipIndex].SetLoadout(manager.GetWeaponPrefab(f16Loadout.LeftWingtip), weaponSlot);
            pylons[leftOuterPylonIndex].SetLoadout(manager.GetWeaponPrefab(f16Loadout.LeftOuterPylon), weaponSlot);
            pylons[leftMiddlePylonIndex].SetLoadout(manager.GetWeaponPrefab(f16Loadout.LeftMiddlePylon), weaponSlot);
            pylons[rightMiddlePylonIndex].SetLoadout(manager.GetWeaponPrefab(f16Loadout.RightMiddlePylon), weaponSlot);
            pylons[rightOuterPylonIndex].SetLoadout(manager.GetWeaponPrefab(f16Loadout.RightOuterPylon), weaponSlot);
            pylons[rightWingtipIndex].SetLoadout(manager.GetWeaponPrefab(f16Loadout.RightWingtip), weaponSlot);
        }
    }
}