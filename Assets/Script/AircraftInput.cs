using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftInput : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private AircraftScript aircraft = null;
        [SerializeField] private AircraftControls controls = null;

        private readonly Queue<WeaponCommand> _weaponCommands = new();

        private static float Smooth(float current, float target)
        {
            const float releaseRate = 3f, inputRate = 3f;
            return Mathf.MoveTowards(current,
                                     target,
                                     (target == 0f ? releaseRate : inputRate) * Time.deltaTime);
        }

        private void FixedUpdate()
        {
            while (_weaponCommands.Count > 0)
            {
                switch (_weaponCommands.Dequeue())
                {
                    case WeaponCommand.Cycle:
                        aircraft.CycleWeapon();
                        break;

                    case WeaponCommand.FireStart:
                        aircraft.FireWeaponStart();
                        break;

                    case WeaponCommand.FireStop:
                        aircraft.FireWeaponStop();
                        break;

                    case WeaponCommand.DispenseFlare:
                        aircraft.DispenseFlare();
                        break;

                    case WeaponCommand.DispenseChaff:
                        aircraft.DispenseChaff();
                        break;
                }
            }
        }

        private void Update()
        {
            UpdateInput();
            if (!GameInput.UIInteraction.IsPressed())
                UpdateThrottle();

            UpdateWeapons();
            UpdateAcm();
        }

        private void OnDisable() => ClearWeaponCommands();

        private void UpdateInput()
        {
            Vector3 input = new(GameInput.Pitch.ReadValue<float>(),
                                GameInput.Yaw.ReadValue<float>(),
                                GameInput.Roll.ReadValue<float>());
            controls.Stick = new Vector3(Smooth(controls.Stick.x, input.x),
                                         Smooth(controls.Stick.y, input.y),
                                         Smooth(controls.Stick.z, input.z));
        }

        private void UpdateThrottle()
        {
            const float throttleStep = 0.1f;
            controls.SetThrottle(controls.Throttle + GameInput.Throttle.ReadValue<float>() * throttleStep);
        }

        private void UpdateAcm()
        {
            AircraftRadar radar = aircraft.Radar;
            bool pressed = GameInput.AcmLock.WasPressedThisFrame();
            if (!pressed && radar.Mode != RadarMode.Acm)
                return;

            Vector3 direction = GetComponent<AircraftPlayerUi>().RadarAimDirection;
            if (pressed)
                radar.ToggleAcm(direction);
            else
                radar.UpdateAcmDirection(direction);
        }

        private void UpdateWeapons()
        {
            if (GameInput.Reload.WasPressedThisFrame())
                aircraft.Reload();

            if (GameInput.CycleWeapon.WasPressedThisFrame())
                _weaponCommands.Enqueue(WeaponCommand.Cycle);

            if (GameInput.Fire.WasPressedThisFrame() && !GameInput.UIInteraction.IsPressed())
                _weaponCommands.Enqueue(WeaponCommand.FireStart);

            if (GameInput.Fire.WasReleasedThisFrame() || GameInput.UIInteraction.WasPressedThisFrame())
                _weaponCommands.Enqueue(WeaponCommand.FireStop);

            if (GameInput.DispenseFlare.WasPressedThisFrame())
                _weaponCommands.Enqueue(WeaponCommand.DispenseFlare);

            if (GameInput.DispenseChaff.WasPressedThisFrame())
                _weaponCommands.Enqueue(WeaponCommand.DispenseChaff);
        }

        internal void ClearWeaponCommands() => _weaponCommands.Clear();
    }
}