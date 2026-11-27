using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class RwrThreatIcon : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private RectTransform _transform = null;
        [SerializeField] private Image symbol = null;
        [SerializeField] private TMP_Text threatText = null;
        [SerializeField] private CanvasGroup visibility = null;

        [Header("Symbols"), SerializeField] private Sprite[] airborneSprites = null, groundSprites = null;

        [Header("Presentation"), SerializeField] private string emitterCode = "?";
        [SerializeField] private WesternRwrSymbology symbology = WesternRwrSymbology.DomainSymbols;
        [SerializeField] private RwrThreatDomain domain;
        [SerializeField] private RwrThreatState state;

        private void OnEnable() => UpdateAppearance();

        private void Update() => UpdateFlash();

        private void UpdateAppearance()
        {
            symbol.enabled = symbology == WesternRwrSymbology.DomainSymbols && domain != RwrThreatDomain.Unknown;
            if (domain == RwrThreatDomain.Unknown)
                symbol.sprite = null;
            else
            {
                Sprite[] domainSprites = domain == RwrThreatDomain.Airborne ? airborneSprites : groundSprites;
                symbol.sprite = domainSprites[(int)state];
            }
            threatText.text = emitterCode;
            
            UpdateFlash();
        }

        private void UpdateFlash()
        {
            const float launchFlashRate = 2f,
                        dimmedAlpha = 0.15f,
                        dimmingPhaseStart = 0.5f;
            bool shouldDim = state == RwrThreatState.Launch && Mathf.Repeat(Time.time * launchFlashRate, 1f) >= dimmingPhaseStart;
            visibility.alpha = shouldDim ? dimmedAlpha : 1f;
        }

        internal void SetSymbology(WesternRwrSymbology threatSymbology)
        {
            symbology = threatSymbology;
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

        internal void SetBearing(float bearing, float normalizedRadius)
        {
            Rect area = ((RectTransform)_transform.parent).rect;
            float angle = bearing * Mathf.Deg2Rad, radius = area.width * 0.5f * normalizedRadius;
            _transform.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
        }
    }
}