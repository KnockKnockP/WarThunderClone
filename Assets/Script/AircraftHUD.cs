using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal abstract class AircraftHUD : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private RectTransform hud = null;
        [SerializeField] private RectTransform pipper = null;
        [SerializeField] private Image pipperImage = null;
        [SerializeField] private AcmScanIndicator acmIndicator = null;
        private Canvas _canvas;
        protected Camera HudCamera { get; private set; }
        protected AircraftHmd Hmd { get; private set; }

        protected float HudScaleFactor => _canvas.scaleFactor;
        protected RectTransform Pipper => pipper;
        protected Image PipperImage => pipperImage;

        [Header("Symbols"), SerializeField] private Sprite pipperSprite = null;
        protected Sprite PipperSprite => pipperSprite;

        protected AircraftScript Aircraft { get; private set; }
        protected AircraftGun Gun { get; private set; }

        //AI
        protected static void SetCcipLine(RectTransform ccipLine,
                                          Vector3 startPosition,
                                          Vector3 endPosition)
        {
            Vector2 start = ccipLine.parent.InverseTransformPoint(startPosition),
                    end = ccipLine.parent.InverseTransformPoint(endPosition),
                    direction = end - start;
            ccipLine.anchoredPosition = start;
            ccipLine.sizeDelta = new Vector2(ccipLine.sizeDelta.x, direction.magnitude);
            SetCcipLineRotation(ccipLine, direction);
            ccipLine.gameObject.SetActive(true);
        }

        //AI
        private static void SetCcipLineRotation(RectTransform ccipLine, Vector2 direction)
        {
            const float verticalAxisOffsetDegrees = 90f;
            ccipLine.localRotation = Quaternion.Euler(0f,
                                                      0f,
                                                      Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - verticalAxisOffsetDegrees);
        }

        private void LateUpdate()
        {
            if (acmIndicator != null)
                acmIndicator.SetData(Aircraft.Radar, HudCamera);

            if (!AnchorToAircraftForward())
                return;

            UpdateDisplay();
        }

        internal void Initialize(AircraftScript aircraft, AircraftHmd hmd)
        {
            Aircraft = aircraft;
            Hmd = hmd;
            Gun = aircraft.GetComponent<AircraftGun>();
            HudCamera = FindAnyObjectByType<Camera>();
            _canvas = hud.GetComponentInParent<Canvas>();
        }

        protected abstract void UpdateDisplay();

        //AI
        private bool AnchorToAircraftForward()
        {
            Vector3 screenPoint = HudCamera.WorldToScreenPoint(HudCamera.transform.position + Aircraft.transform.forward * HudCamera.farClipPlane);
            if (screenPoint.z <= HudCamera.nearClipPlane)
            {
                hud.gameObject.SetActive(false);
                return false;
            }

            RectTransform parent = (RectTransform)hud.parent;
            bool visible = RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,
                                                                                   screenPoint,
                                                                                   null,
                                                                                   out Vector2 position);
            hud.gameObject.SetActive(visible);
            if (visible)
            {
                Vector2 anchor = hud.anchorMin + Vector2.Scale(hud.anchorMax - hud.anchorMin, hud.pivot);
                hud.anchoredPosition = position - parent.rect.min - Vector2.Scale(parent.rect.size, anchor);
            }

            return visible;
        }

        protected void UpdateBoresight(RectTransform boresight)
        {
            bool visible = TryProjectToHud(HudCamera.transform.position + Aircraft.transform.forward * HudCamera.farClipPlane, out Vector2 position);
            boresight.gameObject.SetActive(visible);
            if (visible)
                boresight.anchoredPosition = position;
        }

        protected void UpdateGunPipper()
        {
            pipperImage.sprite = pipperSprite;
            SetPipperPosition(Gun.GetPredictionPoint());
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

        //AI
        protected void SetCcipLine(RectTransform ccipLine, Vector3 worldPoint)
        {
            Vector3 screenUp = HudCamera.WorldToScreenPoint(worldPoint + Vector3.up) - HudCamera.WorldToScreenPoint(worldPoint);
            SetCcipLineRotation(ccipLine, screenUp);
        }

        //AI
        protected bool TryProjectToHud(Vector3 worldPoint, out Vector2 position)
        {
            Vector3 screenPoint = HudCamera.WorldToScreenPoint(worldPoint);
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