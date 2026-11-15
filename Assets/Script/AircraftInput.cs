using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftInput : MonoBehaviour
    {
        private AircraftScript _aircraft;

        internal Vector3 Stick { get; set; }
        internal float Throttle { get; private set; } = 1f;

        private readonly Queue<WeaponCommand> _weaponCommands = new();

        private static float Smooth(float current, float target) => Mathf.MoveTowards(current, target, (target == 0f ? 4f : 2f) * Time.deltaTime);

        private void Awake() => _aircraft = GetComponent<AircraftScript>();

        private void FixedUpdate()
        {
            while (_weaponCommands.Count > 0)
            {
                switch (_weaponCommands.Dequeue())
                {
                    case WeaponCommand.Cycle:
                        _aircraft.CycleWeapon();
                        break;

                    case WeaponCommand.FireStart:
                        _aircraft.FireWeaponStart();
                        break;

                    case WeaponCommand.FireStop:
                        _aircraft.FireWeaponStop();
                        break;

                    case WeaponCommand.DispenseFlare:
                        _aircraft.DispenseFlare();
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
        }

        private void OnDisable() => ClearWeaponCommands();

        private void UpdateInput()
        {
            Vector3 input = new(GameInput.Pitch.ReadValue<float>(),
                                GameInput.Yaw.ReadValue<float>(),
                                GameInput.Roll.ReadValue<float>());
            Stick = new Vector3(Smooth(Stick.x, input.x),
                                Smooth(Stick.y, input.y),
                                Smooth(Stick.z, input.z));
        }

        private void UpdateThrottle() => SetThrottle(Throttle + GameInput.Throttle.ReadValue<float>() * 0.1f);

        internal void SetThrottle(float throttle) => Throttle = Mathf.Clamp01(throttle);

        private void UpdateWeapons()
        {
            if (GameInput.CycleWeapon.WasPressedThisFrame())
                _weaponCommands.Enqueue(WeaponCommand.Cycle);

            if (GameInput.Fire.WasPressedThisFrame() && !GameInput.UIInteraction.IsPressed())
                _weaponCommands.Enqueue(WeaponCommand.FireStart);

            if (GameInput.Fire.WasReleasedThisFrame() || GameInput.UIInteraction.WasPressedThisFrame())
                _weaponCommands.Enqueue(WeaponCommand.FireStop);

            if (GameInput.DispenseFlare.WasPressedThisFrame())
                _weaponCommands.Enqueue(WeaponCommand.DispenseFlare);
        }

        internal void ClearWeaponCommands() => _weaponCommands.Clear();
    }
}