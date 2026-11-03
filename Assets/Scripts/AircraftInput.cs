using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    [RequireComponent(typeof(AircraftScript))]
    internal sealed class AircraftInput : MonoBehaviour
    {
        private enum WeaponCommand
        {
            Cycle,
            FireStart,
            FireStop
        }

        private AircraftScript _aircraft;
        internal AircraftMouseAim MouseAim;

        internal Vector3 KeyboardInput_;
        internal float Throttle { get; private set; } = 1f;

        private readonly Queue<WeaponCommand> _weaponCommands = new();

        private void Awake() => _aircraft = GetComponent<AircraftScript>();
        
        private void Update()
        {
            UpdateInput();
            UpdateThrottle();

            UpdateWeapons();
        }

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
                }
            }
        }

        private void UpdateInput()
        {
            KeyboardInput_.x = Input.GetAxisRaw("Vertical");
            KeyboardInput_.z = -Input.GetAxisRaw("Horizontal");

            if (Input.GetKey(KeyCode.Q))
                KeyboardInput_.y = -1f;
            else if (Input.GetKey(KeyCode.E))
                KeyboardInput_.y = 1f;
            else
                KeyboardInput_.y = 0f;
        }

        private void UpdateThrottle()
        {
            Throttle += Input.mouseScrollDelta.y * 0.1f;
            Throttle = Mathf.Clamp01(Throttle);
        }
        
        private void UpdateWeapons()
        {
            if (Input.GetKeyDown(KeyCode.Tab))
                _weaponCommands.Enqueue(WeaponCommand.Cycle);
            
            if (Input.GetMouseButtonDown(0))
                _weaponCommands.Enqueue(WeaponCommand.FireStart);
            
            if (Input.GetMouseButtonUp(0))
                _weaponCommands.Enqueue(WeaponCommand.FireStop);
        }
    }
}