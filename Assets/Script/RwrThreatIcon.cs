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
        //Hz
        [Min(0.1f), SerializeField] private float launchFlashRate = 2f;
        [Range(0f, 1f), SerializeField] private float dimmedAlpha = 0.15f;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (symbol != null && threatText != null && visibility != null && airborneSprites?.Length == 3 && groundSprites?.Length == 3)
                UpdateAppearance();
        }
#endif

        private void OnEnable() => UpdateAppearance();

        private void Update() => UpdateFlash();

        private void UpdateAppearance()
        {
            symbol.enabled = symbology == WesternRwrSymbology.DomainSymbols && domain != RwrThreatDomain.Unknown;
            symbol.sprite = domain == RwrThreatDomain.Unknown ? null : (domain == RwrThreatDomain.Airborne ? airborneSprites : groundSprites)[(int)state];
            threatText.text = emitterCode;
            
            UpdateFlash();
        }

        private void UpdateFlash() => visibility.alpha = state == RwrThreatState.Launch && Mathf.Repeat(Time.time * launchFlashRate, 1f) >= 0.5f ? dimmedAlpha : 1f;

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