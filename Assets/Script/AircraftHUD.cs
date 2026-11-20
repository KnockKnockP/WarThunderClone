using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal abstract class AircraftHUD : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private RectTransform hud = null;
        [SerializeField] private RectTransform pipper = null;
        [SerializeField] private Image pipperImage = null;
        private Camera _camera;
        private Canvas _canvas;
        protected Camera HudCamera => _camera;
        protected float HudScaleFactor => _canvas.scaleFactor;
        protected RectTransform Pipper => pipper;
        protected Image PipperImage => pipperImage;

        [Header("Symbols"), SerializeField] private Sprite pipperSprite = null;
        protected Sprite PipperSprite => pipperSprite;

        protected AircraftScript Aircraft { get; private set; }
        protected AircraftGun Gun { get; private set; }
        
        internal void Initialize(AircraftScript aircraft)
        {
            Aircraft = aircraft;
            Gun = aircraft.GetComponent<AircraftGun>();
            _camera = FindAnyObjectByType<Camera>();
            _canvas = hud.GetComponentInParent<Canvas>();
        }

        protected void UpdateGunPipper()
        {
            pipperImage.sprite = pipperSprite;
            if (Gun.TryGetImpactPoint(out Vector3 impactPoint))
                SetPipperPosition(impactPoint);
            else
                pipper.gameObject.SetActive(false);
        }

        protected bool UpdateBombPipper(out Vector3 impactPoint)
        {
            pipperImage.sprite = pipperSprite;
            impactPoint = default;
            if (Aircraft.GetNextWeapon() is not Bomb bomb)
                return false;

            bool hasImpactPoint = bomb.TryGetImpactPoint(Aircraft.GetPointVelocity(bomb.ReleasePosition), out impactPoint);
            return hasImpactPoint && SetPipperPosition(impactPoint);
        }

        protected bool SetPipperPosition(Vector3 worldPoint)
        {
            bool visible = TryProjectToHud(worldPoint, out Vector2 position);
            pipper.gameObject.SetActive(visible);
            if (visible)
                pipper.anchoredPosition = position;

            return visible;
        }

        protected void SetCcipLine(RectTransform ccipLine, Vector3 worldPoint)
        {
            Vector3 screenUp = _camera.WorldToScreenPoint(worldPoint + Vector3.up) - _camera.WorldToScreenPoint(worldPoint);
            ccipLine.localRotation = Quaternion.Euler(0f,
                                                      0f,
                                                      Mathf.Atan2(screenUp.y, screenUp.x) * Mathf.Rad2Deg - 90f);
        }

        private bool TryProjectToHud(Vector3 worldPoint, out Vector2 position)
        {
            Vector3 screenPoint = _camera.WorldToScreenPoint(worldPoint);
            if (screenPoint.z <= 0f)
            {
                position = default;
                return false;
            }

            Camera canvasCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(hud,
                                                                           screenPoint,
                                                                           canvasCamera,
                                                                           out position);
        }
    }
}