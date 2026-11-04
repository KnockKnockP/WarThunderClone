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
            get => _state;
            set
            {
                _state = value;

                Cursor.lockState = value switch
                {
                    CursorState.FreeLook => CursorLockMode.Locked,
                    _ => CursorLockMode.None
                };
                Cursor.visible = value == CursorState.UI;
            }
        }

        private void Awake() => State = CursorState.FreeLook;
    }
}