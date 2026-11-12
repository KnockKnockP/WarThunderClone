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
        [SerializeField] private RectTransform ccipLine;

        [Header("Symbols"), SerializeField] private Sprite boresightSprite;
        [SerializeField] private Sprite pipperSprite;

        private AircraftScript _aircraft;
        private AircraftGun _gun;
        private Camera _camera;
        private Canvas _canvas;

        internal void Initialize(AircraftScript aircraft)
        {
            _aircraft = aircraft;
            _gun = aircraft.GetComponent<AircraftGun>();
            _camera = FindAnyObjectByType<Camera>();
            _canvas = hud.GetComponentInParent<Canvas>();
        }

        private void LateUpdate()
        {
            bool gunMode = _gun != null && _aircraft.SelectedWeapon == _gun.Weapon,
                 sidewinderMode = _aircraft.SelectedWeapon == WeaponType.AIM_9L,
                 ordnanceMode = _aircraft.SelectedWeapon == WeaponType.Mk_82;
            ammoText.gameObject.SetActive(gunMode ||
                                          sidewinderMode ||
                                          ordnanceMode);
            if (!ordnanceMode)
                ccipLine.gameObject.SetActive(false);

            if (gunMode)
                UpdateGunDisplay();
            else if (sidewinderMode)
                UpdateSidewinderDisplay();
            else if (ordnanceMode)
                UpdateOrdnanceDisplay();
            else
                pipper.gameObject.SetActive(false);
        }

        private void UpdateGunDisplay()
        {
            ammoText.text = $"G\n{_aircraft.Ammo / 100}";
            pipperImage.sprite = pipperSprite;
            
            if (_gun.TryGetImpactPoint(out Vector3 impactPoint))
                SetPipperPosition(impactPoint);
            else
                pipper.gameObject.SetActive(false);
        }

        private void UpdateSidewinderDisplay()
        {
            ammoText.text = $"SW\n{_aircraft.Ammo}";

            IrMissile missile = _aircraft.GetNextWeapon() as IrMissile;
            IrSeeker seeker = missile != null ? missile.Seeker : null;
            bool hasIrSource = seeker != null && seeker.HasIrSource;
            pipperImage.sprite = hasIrSource ? pipperSprite : boresightSprite;

            Vector3 direction = hasIrSource ? seeker.IrSourceDirection : _aircraft.transform.forward;
            SetPipperPosition(_camera.transform.position + direction);
        }

        private void UpdateOrdnanceDisplay()
        {
            ammoText.text = "ORD";
            pipperImage.sprite = pipperSprite;

            Bomb bomb = _aircraft.GetNextWeapon() as Bomb;
            if (bomb != null && bomb.TryGetImpactPoint(_aircraft.GetPointVelocity(bomb.ReleasePosition), out Vector3 impactPoint))
            {
                if (SetPipperPosition(impactPoint))
                    SetCcipLine(impactPoint);
                else
                    ccipLine.gameObject.SetActive(false);
            }
            else
            {
                pipper.gameObject.SetActive(false);
                ccipLine.gameObject.SetActive(false);
            }
        }

        private void SetCcipLine(Vector3 impactPoint)
        {
            Vector3 screenUp = _camera.WorldToScreenPoint(impactPoint + Vector3.up) - _camera.WorldToScreenPoint(impactPoint);
            ccipLine.anchoredPosition = pipper.anchoredPosition;
            ccipLine.localRotation = Quaternion.Euler(0f,
                                                      0f,
                                                      Mathf.Atan2(screenUp.y, screenUp.x) * Mathf.Rad2Deg - 90f);
            ccipLine.gameObject.SetActive(true);
        }

        private bool SetPipperPosition(Vector3 worldPoint)
        {
            Vector3 screenPoint = _camera.WorldToScreenPoint(worldPoint);
            bool visible = screenPoint.z > 0f;
            pipper.gameObject.SetActive(visible);
            if (!visible)
               return false;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(hud,
                                                                    screenPoint,
                                                                    _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera,
                                                                    out Vector2 position);
            pipper.anchoredPosition = position;
            return true;
        }
    }
}