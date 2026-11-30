using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class RwrThreatIcon : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private RectTransform _transform = null;
        [SerializeField] private Image symbol = null, airborneSymbol = null;
        [SerializeField] private TMP_Text threatText = null;
        [SerializeField] private CanvasGroup visibility = null;

        [Header("Symbols"), SerializeField] private Sprite trackingSprite = null, missileSprite = null;

        [Header("Presentation"), SerializeField] private string emitterCode = "?";
        [SerializeField] private WesternRwrSymbology symbology = WesternRwrSymbology.DomainSymbols;
        [SerializeField] private RwrThreatDomain domain;
        [SerializeField] private RwrThreatState state;
        private bool _flashOnLaunch = true;

        private void OnEnable() => UpdateAppearance();

        private void Update() => UpdateFlash();

        private void UpdateAppearance()
        {
            bool missile = emitterCode == "M" && state == RwrThreatState.Launch, showSymbols = symbology == WesternRwrSymbology.DomainSymbols;
            symbol.sprite = missile ? missileSprite : trackingSprite;
            symbol.enabled = showSymbols && state != RwrThreatState.Search;
            airborneSymbol.enabled = showSymbols && domain == RwrThreatDomain.Airborne && !missile;
            threatText.text = emitterCode;
            
            UpdateFlash();
        }

        //AI
        private void UpdateFlash()
        {
            const float launchFlashRate = 2f,
                        dimmedAlpha = 0.15f,
                        dimmingPhaseStart = 0.5f;
            bool shouldDim = _flashOnLaunch && state == RwrThreatState.Launch && Mathf.Repeat(Time.time * launchFlashRate, 1f) >= dimmingPhaseStart;
            visibility.alpha = shouldDim ? dimmedAlpha : 1f;
        }

        internal void SetPresentation(WesternRwrSymbology threatSymbology, bool flashOnLaunch)
        {
            symbology = threatSymbology;
            _flashOnLaunch = flashOnLaunch;
            UpdateAppearance();
        }

        internal void SetThreat(string code,
                                RwrThreatDomain threatDomain,
                                RwrThreatState threatState)
        {
            emitterCode = code;
            domain = threatDomain;
            state = threatState;
            UpdateAppearance();
        }

        //AI
        internal void SetBearing(float bearing, float normalizedRadius)
        {
            Rect area = ((RectTransform)_transform.parent).rect;
            float angle = bearing * Mathf.Deg2Rad, radius = area.width * 0.5f * normalizedRadius;
            _transform.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
        }
    }
}