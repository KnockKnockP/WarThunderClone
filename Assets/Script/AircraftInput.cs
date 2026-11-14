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
            if (!Input.GetKey(KeyCode.LeftAlt))
                UpdateThrottle();

            UpdateWeapons();
        }

        private void OnDisable() => ClearWeaponCommands();

        private void UpdateInput()
        {
            Vector3 keyboard;
            keyboard.x = Input.GetAxisRaw("Aircraft Vertical");
            keyboard.z = -Input.GetAxisRaw("Aircraft Horizontal");

            if (Input.GetKey(KeyCode.Q))
                keyboard.y = -1f;
            else if (Input.GetKey(KeyCode.E))
                keyboard.y = 1f;
            else
                keyboard.y = 0f;

            Stick = new Vector3(Smooth(Stick.x, keyboard.x),
                                Smooth(Stick.y, keyboard.y),
                                Smooth(Stick.z, keyboard.z));
        }

        private void UpdateThrottle() => SetThrottle(Throttle + Input.mouseScrollDelta.y * 0.1f);

        internal void SetThrottle(float throttle) => Throttle = Mathf.Clamp01(throttle);

        private void UpdateWeapons()
        {
            if (Input.GetKeyDown(KeyCode.Tab))
                _weaponCommands.Enqueue(WeaponCommand.Cycle);

            if (Input.GetMouseButtonDown(0) && !Input.GetKey(KeyCode.LeftAlt))
                _weaponCommands.Enqueue(WeaponCommand.FireStart);

            if (Input.GetMouseButtonUp(0) || Input.GetKeyDown(KeyCode.LeftAlt))
                _weaponCommands.Enqueue(WeaponCommand.FireStop);

            if (Input.GetKeyDown(KeyCode.LeftShift))
                _weaponCommands.Enqueue(WeaponCommand.DispenseFlare);
        }

        internal void ClearWeaponCommands() => _weaponCommands.Clear();
    }
}