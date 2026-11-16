using UnityEngine;

namespace WarThunderClone
{
    internal sealed class F14Script : AircraftScript
    {
        [Header("Dependencies"), SerializeField] private AeroBody aeroBody = null;

        [Header("Infrared"), SerializeField] private IrSource[] engineSources = null;

        //m/s
        [Header("Initial State"), Min(0f), SerializeField] private float initialSpeed = 200f;
        
        private static void ConfigureBellyPylon(Pylon pylon, WeaponType selection)
        {
            WeaponScript prefab = LoadoutManager.Instance.GetWeaponPrefab(selection);
            pylon.SetLoadout(selection == WeaponType.AIM_7M ? prefab : null, 0);
            pylon.SetLoadout(selection == WeaponType.AIM_54C ? prefab : null, 1);
        }

        protected override void Start()
        {
            base.Start();

            rigidbody.linearVelocity = rigidbody.rotation * Vector3.forward * initialSpeed;
            rigidbody.angularVelocity = Vector3.zero;

            ResetTelemetry();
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
            if (loadout is not F14AircraftLoadoutDefinition f14Loadout)
                return;

            LoadoutManager manager = LoadoutManager.Instance;
            f14Loadout.ValidateLoadout();
            pylons[0].SetLoadout(manager.GetWeaponPrefab(f14Loadout.LeftOuterPylonSide), 0);
            pylons[1].SetLoadout(manager.GetWeaponPrefab(f14Loadout.RightOuterPylonSide), 0);
            //pylons[0].SetLoadout(null, 2);
            //pylons[1].SetLoadout(null, 2);

            WeaponScript mk82 = manager.GetWeaponPrefab(WeaponType.Mk_82);
            if (f14Loadout.LeftOuterPylonBottom == WeaponType.Mk_82)
            {
                pylons[0].SetLoadout(mk82, 1);
                pylons[0].SetLoadout(mk82, 2);
            } else
                pylons[0].SetLoadout(manager.GetWeaponPrefab(f14Loadout.LeftOuterPylonBottom), 1);
            if (f14Loadout.RightOuterPylonBottom == WeaponType.Mk_82)
            {
                pylons[1].SetLoadout(mk82, 1);
                pylons[1].SetLoadout(mk82, 2);
            } else
                pylons[1].SetLoadout(manager.GetWeaponPrefab(f14Loadout.RightOuterPylonBottom), 1);

            ConfigureBellyPylon(pylons[2], f14Loadout.BellyStation3);
            ConfigureBellyPylon(pylons[3], f14Loadout.BellyStation4);
            ConfigureBellyPylon(pylons[4], f14Loadout.BellyStation5);
            ConfigureBellyPylon(pylons[5], f14Loadout.BellyStation6);
        }

        private void UpdateFlightControls()
        {
            float pull = -aircraftInput.Stick.x;
            aeroBody.PitchG = pull >= 0f ? pull * (aeroBody.MaximumG - 1f) + 1f : pull * (1f - aeroBody.MinimumG) + 1f;
            aeroBody.YawG = aircraftInput.Stick.y * aeroBody.MaximumYawG;
            aeroBody.RollRate = aircraftInput.Stick.z * aeroBody.MaximumRollRate;
            aeroBody.Throttle = aircraftInput.Throttle;
        }

        private void UpdateEngineIrSources()
        {
            foreach (IrSource source in engineSources)
                source.Level = aircraftInput.Throttle;
        }
    }
}