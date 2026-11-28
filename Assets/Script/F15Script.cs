namespace WarThunderClone
{
    internal sealed class F15Script : AircraftScript
    {
        private static void ConfigureCftPylon(Pylon pylon, WeaponType selection)
        {
            const int bombSlots = 6, totalSlots = 8;
            WeaponScript prefab = LoadoutManager.Instance.GetWeaponPrefab(selection);
            for (int i = 0; i < totalSlots; i++)
            {
                WeaponType slotWeapon = i < bombSlots ? WeaponType.Mk_82 : WeaponType.AIM_7M;
                pylon.SetLoadout(selection == slotWeapon ? prefab : null, i);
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
            const int leftWingIndex = 0,
                      rightWingIndex = 1,
                      leftCftIndex = 2,
                      rightCftIndex = 3,
                      bellyIndex = 4,
                      inboardSlot = 0,
                      outboardSlot = 1,
                      bottomSlot = 2;

            F15AircraftLoadoutDefinition f15Loadout = (F15AircraftLoadoutDefinition)loadout;
            LoadoutManager manager = LoadoutManager.Instance;
            pylons[leftWingIndex].SetLoadout(manager.GetWeaponPrefab(f15Loadout.LeftWingInboard), inboardSlot);
            pylons[leftWingIndex].SetLoadout(manager.GetWeaponPrefab(f15Loadout.LeftWingOutboard), outboardSlot);
            pylons[leftWingIndex].SetLoadout(manager.GetWeaponPrefab(f15Loadout.LeftWingBottom), bottomSlot);
            pylons[rightWingIndex].SetLoadout(manager.GetWeaponPrefab(f15Loadout.RightWingInboard), inboardSlot);
            pylons[rightWingIndex].SetLoadout(manager.GetWeaponPrefab(f15Loadout.RightWingOutboard), outboardSlot);
            pylons[rightWingIndex].SetLoadout(manager.GetWeaponPrefab(f15Loadout.RightWingBottom), bottomSlot);
            ConfigureCftPylon(pylons[leftCftIndex], f15Loadout.LeftCft);
            ConfigureCftPylon(pylons[rightCftIndex], f15Loadout.RightCft);
            pylons[bellyIndex].SetLoadout(manager.GetWeaponPrefab(f15Loadout.Belly), 0);
        }
    }
}