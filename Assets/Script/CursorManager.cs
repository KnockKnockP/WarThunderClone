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
        internal CursorState State
        {
            set
            {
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