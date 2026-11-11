using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class AircraftHUD : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private RectTransform hud;
        [SerializeField] private RectTransform pipper;
        [SerializeField] private Image pipperImage;
        [SerializeField] private Text ammoText;

        [Header("Symbols"), SerializeField] private Sprite boresightSprite;
        [SerializeField] private Sprite pipperSprite;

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
            bool gunMode = _gun != null && _aircraft.SelectedWeapon == _gun.Weapon, sidewinderMode = _aircraft.SelectedWeapon == WeaponType.AIM_9L;
            ammoText.gameObject.SetActive(gunMode || sidewinderMode);

            if (gunMode)
            {
                ammoText.text = $"G\n{_aircraft.Ammo / 100}";
                
                pipperImage.sprite = pipperSprite;
                SetMarkerPosition(_gun.TryGetImpactPoint());
            }
            else if (sidewinderMode)
            {
                ammoText.text = $"SW\n{_aircraft.Ammo}";
                
                IrMissile missile = _aircraft.GetNextWeapon() as IrMissile;
                IrSeeker seeker = missile != null ? missile.Seeker : null;
                bool hasIrSource = seeker != null && seeker.HasIrSource;
                pipperImage.sprite = hasIrSource ? pipperSprite : boresightSprite;

                Vector3 direction = hasIrSource ? seeker.IrSourceDirection : _aircraft.transform.forward;
                SetMarkerPosition(_camera.transform.position + direction * 1000f);
            }
            else
                pipper.gameObject.SetActive(false);
        }

        private void SetMarkerPosition(Vector3 worldPoint)
        {
            Vector3 screenPoint = _camera.WorldToScreenPoint(worldPoint);
            bool visible = screenPoint.z > 0f;
            pipper.gameObject.SetActive(visible);
            if (!visible)
                return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(hud,
                                                                    screenPoint,
                                                                    null,
                                                                    out Vector2 position);
            pipper.anchoredPosition = position;
        }
    }
}