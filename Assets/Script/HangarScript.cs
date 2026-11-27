using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class HangarScript : MonoBehaviour
    {
        [Header("Navigation"), SerializeField] private GameObject mainMenu = null;

        [Header("Contents"), SerializeField] private Transform aircraftList = null;
        [SerializeField] private RectTransform loadoutContent = null;
        [SerializeField] private TMP_Text aircraftTitle = null;
        private readonly Dictionary<AircraftType, Button> _aircraftButtons = new();
        private AircraftType _selectedAircraft = AircraftType.F_14;
        private AircraftLoadoutDefinition _selectedLoadout;

        [Header("UI Prefabs"), SerializeField] private Button aircraftButtonPrefab = null;
        [SerializeField] private TMP_Text textPrefab = null;
        [SerializeField] private HangarDropdown dropdownPrefab = null;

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

        private void SelectAircraft(AircraftType aircraft)
        {
            _selectedAircraft = aircraft;

            aircraftTitle.text = aircraft.ToString();
            foreach (KeyValuePair<AircraftType, Button> entry in _aircraftButtons)
                entry.Value.interactable = entry.Key != aircraft;

            _selectedLoadout = LoadoutManager.Instance.GetLoadout(aircraft);
            RefreshLoadoutUI();
        }

        internal void RefreshLoadoutUI()
        {
            for (int i = loadoutContent.childCount - 1; i >= 0; --i)
            {
                GameObject row = loadoutContent.GetChild(i).gameObject;
                row.SetActive(false);
                Destroy(row);
            }

            if (_selectedLoadout != null)
                _selectedLoadout.BuildUI(this);
        }

        internal void AddText(string text) => Instantiate(textPrefab, loadoutContent).text = text;

        internal void AddDropdown(string text,
                                  WeaponType[] options,
                                  WeaponType selection,
                                  Action<WeaponType> onChanged) => Instantiate(dropdownPrefab, loadoutContent).Initialize(text,
                                                                                                                          options,
                                                                                                                          selection,
                                                                                                                          onChanged);

        public void BackToMainMenu()
        {
            mainMenu.SetActive(true);
            gameObject.SetActive(false);
        }
    }
}