using UnityEngine;
using UnityEngine.InputSystem;

namespace WarThunderClone
{
    internal static class GameInput
    {
        internal static InputAction Pitch { get; private set; }
        internal static InputAction Roll { get; private set; }
        internal static InputAction Yaw { get; private set; }
        internal static InputAction Throttle { get; private set; }
        internal static InputAction CycleWeapon { get; private set; }
        internal static InputAction Fire { get; private set; }
        internal static InputAction Reload { get; private set; }
        internal static InputAction DispenseFlare { get; private set; }
        internal static InputAction DispenseChaff { get; private set; }

        internal static InputAction Look { get; private set; }
        internal static InputAction Zoom { get; private set; }
        internal static InputAction OrdnanceView { get; private set; }
        internal static InputAction UIInteraction { get; private set; }

        internal static InputAction Aircraft1 { get; private set; }
        internal static InputAction Aircraft2 { get; private set; }
        internal static InputAction Aircraft3 { get; private set; }
        internal static InputAction Aircraft4 { get; private set; }
        internal static InputAction RadarSlew { get; private set; }
        internal static InputAction AcmLock { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            InputActionAsset actions = InputSystem.actions;
            Pitch = actions.FindAction("Aircraft/Pitch", true);
            Roll = actions.FindAction("Aircraft/Roll", true);
            Yaw = actions.FindAction("Aircraft/Yaw", true);
            Throttle = actions.FindAction("Aircraft/Throttle", true);
            CycleWeapon = actions.FindAction("Aircraft/CycleWeapon", true);
            Fire = actions.FindAction("Aircraft/Fire", true);
            Reload = actions.FindAction("Aircraft/Reload", true);
            DispenseFlare = actions.FindAction("Aircraft/DispenseFlare", true);
            DispenseChaff = actions.FindAction("Aircraft/DispenseChaff", true);

            Look = actions.FindAction("Camera/Look", true);
            Zoom = actions.FindAction("Camera/Zoom", true);
            OrdnanceView = actions.FindAction("Camera/OrdnanceView", true);
            UIInteraction = actions.FindAction("Game/UIInteraction", true);

            Aircraft1 = actions.FindAction("Game/Aircraft1", true);
            Aircraft2 = actions.FindAction("Game/Aircraft2", true);
            Aircraft3 = actions.FindAction("Game/Aircraft3", true);
            Aircraft4 = actions.FindAction("Game/Aircraft4", true);
            RadarSlew = actions.FindAction("Radar/Slew", true);
            AcmLock = actions.FindAction("Radar/AcmLock", true);
        }
    }
}