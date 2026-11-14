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

        protected bool SetPipperPosition(Vector3 worldPoint)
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