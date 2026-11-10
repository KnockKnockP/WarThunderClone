using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class HangarDropdown : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private Dropdown dropdown;

        private WeaponType[] _options;
        private Action<WeaponType> _onChanged;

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
            //dropdown.value = 0;
            dropdown.onValueChanged.AddListener(OnValueChanged);
        }

        private void OnValueChanged(int index) => _onChanged?.Invoke(_options[index]);
    }
}