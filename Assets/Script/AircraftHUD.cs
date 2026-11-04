using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class AircraftHUD : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private RectTransform hud;
        [SerializeField] private RectTransform pipper;
        [SerializeField] private Text ammoText;

        private AircraftScript _aircraft;
        private AircraftGun _gun;
        private Camera _camera;

        internal void Initialize(AircraftScript aircraft)
        {
            _aircraft = aircraft;
            _gun = aircraft.GetComponent<AircraftGun>();
            _camera = FindAnyObjectByType<Camera>();
        }

        private void LateUpdate()
        {
            bool visible = _aircraft.SelectedWeapon == _gun.Weapon;
            ammoText.gameObject.SetActive(visible);
            pipper.gameObject.SetActive(visible);

            ammoText.text = $"G\n{_aircraft.Ammo / 100}";

            RectTransformUtility.ScreenPointToLocalPointInRectangle(hud,
                                                                    _camera.WorldToScreenPoint(_gun.TryGetImpactPoint()),
                                                                    null,
                                                                    out Vector2 position);
            pipper.anchoredPosition = position;
        }
    }
}