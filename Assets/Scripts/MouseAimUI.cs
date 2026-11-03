using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class MouseAimUI : MonoBehaviour
    {
        [SerializeField] private Image cursor;

        internal void SetCursor(Vector2 screenPosition, bool visible)
        {
            cursor.enabled = visible;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                                                                    screenPosition,
                                                                    null,
                                                                    out Vector2 position);
            cursor.rectTransform.anchoredPosition = position;
        }
    }
}