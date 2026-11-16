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
        internal RadarReturn Return { get; private set; }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                _display.SelectBrick(this);
        }

        internal void Initialize(RadarDisplay display, RadarReturn radarReturn)
        {
            _display = display;
            _normalColor = image.color;
            Return = radarReturn;
        }

        internal void SetSelected(bool selected) => image.color = selected ? Color.yellow : _normalColor;
    }
}