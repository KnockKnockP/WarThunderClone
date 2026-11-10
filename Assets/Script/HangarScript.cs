using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class HangarScript : MonoBehaviour
    {
        [Header("Navigation"), SerializeField] private GameObject mainMenu;

        [Header("Contents"), SerializeField] private Transform aircraftList;
        [SerializeField] private RectTransform loadoutContent;
        [SerializeField] private TMP_Text aircraftTitle;

        [Header("UI Prefabs"), SerializeField] private Button aircraftButtonPrefab;
        [SerializeField] private TMP_Text textPrefab;
        [SerializeField] private HangarDropdown dropdownPrefab;

        private readonly Dictionary<AircraftType, Button> _aircraftButtons = new();
        private AircraftType _selectedAircraft = AircraftType.F_14;
        private AircraftLoadoutDefinition _selectedLoadout;
        
        private void Awake()
        {
            foreach (AircraftType aircraft in Enum.GetValues(typeof(AircraftType)))
            {
                Button button = Instantiate(aircraftButtonPrefab, aircraftList);
                _aircraftButtons.Add(aircraft, button);
                
                button.GetComponentInChildren<TMP_Text>().text = aircraft.ToString();
                button.onClick.AddListener(() => SelectAircraft(aircraft));
            }
        }
        
        private void OnEnable() => SelectAircraft(_selectedAircraft);
        
        public void BackToMainMenu()
        {
            mainMenu.SetActive(true);
            gameObject.SetActive(false);
        }

        private void SelectAircraft(AircraftType aircraft)
        {
            for (int i = loadoutContent.childCount - 1; i >= 0; --i)
            {
                GameObject row = loadoutContent.GetChild(i).gameObject;
                row.SetActive(false);
                Destroy(row);
            }

            _selectedAircraft = aircraft;
            
            aircraftTitle.text = aircraft.ToString();
            foreach (KeyValuePair<AircraftType, Button> entry in _aircraftButtons)
                entry.Value.interactable = entry.Key != aircraft;
            
            _selectedLoadout = LoadoutManager.Instance.GetLoadout(aircraft);
            if (_selectedLoadout != null)
            {
                _selectedLoadout.Validate();
                _selectedLoadout.BuildUI(this);
            }
            //else
            //    AddText("Customization for this aircraft is not available yet.");
        }

        internal void AddText(string text) => Instantiate(textPrefab, loadoutContent).text = text;

        internal void AddDropdown(string text,
                                  WeaponType[] options,
                                  WeaponType selection,
                                  Action<WeaponType> onChanged)
        {
            AircraftLoadoutDefinition loadout = _selectedLoadout;
            Instantiate(dropdownPrefab, loadoutContent).Initialize(text,
                                                                   options,
                                                                   selection,
                                                                   value =>
                                                                   {
                                                                       onChanged(value);
                                                                       loadout.Validate();
                                                                   });
        }
    }
}