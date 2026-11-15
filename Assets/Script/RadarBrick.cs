using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class RadarBrick : MonoBehaviour, IPointerClickHandler
    {
        [Header("Dependencies"), SerializeField] private Image image = null;
        private RadarDisplay _display;
        private Color _normalColor;

        public void OnPointerClick(PointerEventData eventData)
        {
            SetSelected(false);
            
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _display.SelectBrick((RectTransform)transform);
                SetSelected(true);
            }
        }

        internal void Initialize(RadarDisplay display)
        {
            _display = display;
            _normalColor = image.color;
        }

        internal void SetSelected(bool selected) => image.color = selected ? Color.yellow : _normalColor;
    }
}