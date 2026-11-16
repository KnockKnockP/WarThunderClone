using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class HangarDropdown : MonoBehaviour
    {
        [SerializeField] private TMP_Text label = null;
        [SerializeField] private TMP_Dropdown dropdown = null;
        private WeaponType[] _options;
        private Action<WeaponType> _onChanged;
        private readonly Vector3[] _corners = new Vector3[4];
        private RectTransform _canvas;
        private float _listHeight;

        private void LateUpdate()
        {
            //if (_canvas == null)
            //    return;

            ((RectTransform)dropdown.transform).GetWorldCorners(_corners);
            float below = _canvas.InverseTransformPoint(_corners[0]).y - _canvas.rect.yMin, above = _canvas.rect.yMax - _canvas.InverseTransformPoint(_corners[1]).y;
            dropdown.template.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Min(_listHeight, Mathf.Max(below, above)));
        }

        internal void Initialize(string text,
                                 WeaponType[] options,
                                 WeaponType selection,
                                 Action<WeaponType> onChanged)
        {
            label.text = text;
            _options = (WeaponType[])options.Clone();
            _onChanged = onChanged;

            dropdown.onValueChanged.RemoveListener(OnValueChanged);
            dropdown.ClearOptions();

            List<string> labels = new(_options.Length);
            foreach (WeaponType option in _options)
                labels.Add(option.ToString());

            dropdown.AddOptions(labels);
            dropdown.value = Mathf.Max(0, Array.IndexOf(_options, selection));
            dropdown.onValueChanged.AddListener(OnValueChanged);

            RectTransform item = (RectTransform)dropdown.itemText.transform.parent, content = (RectTransform)item.parent;
            _listHeight = content.rect.height + item.rect.height * (_options.Length - 1);
            dropdown.template.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _listHeight);

            _canvas = (RectTransform)dropdown.GetComponentInParent<Canvas>(true).rootCanvas.transform;
            //Canvas canvas = dropdown.GetComponentInParent<Canvas>(true);
            //_canvas = canvas != null ? (RectTransform)canvas.rootCanvas.transform : null;
        }

        private void OnValueChanged(int index) => _onChanged?.Invoke(_options[index]);
    }
}