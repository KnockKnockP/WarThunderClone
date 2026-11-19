using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Mig29Script : AircraftScript
    {
        internal override float MinimumG => Mathf.Max(aeroBody.MinimumG, aeroBody.Mach > 0.85f ? -1.5f : -2.5f);
        internal override float MaximumG => Mathf.Min(aeroBody.MaximumG, aeroBody.Mach > 0.85f ? 7f : 9f);

        [Header("Infrared"), SerializeField] private IrSource[] engineSources = null;

        private static void ConfigureInnerPylon(Pylon pylon, WeaponType selection)
        {
            WeaponScript prefab = LoadoutManager.Instance.GetWeaponPrefab(selection);
            if (selection == WeaponType.FAB_250)
            {
                pylon.SetLoadout(prefab, 1);
                pylon.SetLoadout(prefab, 2);
            }
            else
                pylon.SetLoadout(prefab, 0);
        }

        private void FixedUpdate()
        {
            UpdateTelemetry();
            UpdateFlightControls();
            aeroBody.Simulate();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            UpdateEngineIrSources();
        }

        protected override void ConfigureLoadout(AircraftLoadoutDefinition loadout)
        {
            if (loadout is not Mig29AircraftLoadoutDefinition mig29Loadout)
                return;

            LoadoutManager manager = LoadoutManager.Instance;
            pylons[0].SetLoadout(manager.GetWeaponPrefab(mig29Loadout.LeftOuterPylon), 0);
            pylons[1].SetLoadout(manager.GetWeaponPrefab(mig29Loadout.LeftMiddlePylon), 0);
            ConfigureInnerPylon(pylons[2], mig29Loadout.LeftInnerPylon);
            ConfigureInnerPylon(pylons[3], mig29Loadout.RightInnerPylon);
            pylons[4].SetLoadout(manager.GetWeaponPrefab(mig29Loadout.RightMiddlePylon), 0);
            pylons[5].SetLoadout(manager.GetWeaponPrefab(mig29Loadout.RightOuterPylon), 0);
        }

        private void UpdateFlightControls()
        {
            float pull = -controls.Stick.x;
            
            aeroBody.PitchG = pull >= 0f ? pull * (MaximumG - 1f) + 1f : pull * (1f - MinimumG) + 1f;
            aeroBody.YawG = controls.Stick.y * aeroBody.MaximumYawG;
            aeroBody.RollRate = controls.Stick.z * aeroBody.MaximumRollRate;
            aeroBody.Throttle = controls.Throttle;
        }

        private void UpdateEngineIrSources()
        {
            foreach (IrSource source in engineSources)
                source.Level = controls.Throttle;
        }
    }
}