using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WarThunderClone
{
    internal sealed class HasContactIcon : MonoBehaviour, IPointerClickHandler
    {
        [Header("Dependencies"), SerializeField] private UiBorder border = null;
        [SerializeField] private TMP_Text threatText = null;
        private HasDisplay _display;
        private Color _normalBorderColor, _normalTextColor;
        internal Agm88Contact Contact { get; private set; }
        internal RectTransform RectTransform => (RectTransform)transform;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                _display.SelectContact(this);
        }

        internal void Initialize(HasDisplay display, Agm88Contact contact)
        {
            _display = display;
            _normalBorderColor = border.color;
            _normalTextColor = threatText.color;
            Contact = contact;
            threatText.text = contact.Assessment.Code;
        }

        internal void SetSelected(bool selected)
        {
            border.color = selected ? Color.yellow : _normalBorderColor;
            threatText.color = selected ? Color.yellow : _normalTextColor;
            threatText.text = Contact.Assessment.Code;
        }
    }
}