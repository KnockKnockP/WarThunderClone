using UnityEngine;

namespace WarThunderClone
{
    internal enum CursorState
    {
        FreeLook,
        UI
    }

    internal sealed class CursorManager : MonoBehaviour
    {
        private CursorState _state;
        internal CursorState State
        {
            set
            {
                _state = value;
                ApplyState(value);
            }
        }

        private static void ApplyState(CursorState state)
        {
            Cursor.lockState = state switch
            {
                CursorState.FreeLook => CursorLockMode.Locked,
                _ => CursorLockMode.None
            };
            Cursor.visible = state == CursorState.UI;
        }

        private void Awake() => State = CursorState.FreeLook;

        private void Update() => ApplyState(_state == CursorState.FreeLook && GameInput.UIInteraction.IsPressed() ? CursorState.UI : _state);
    }
}