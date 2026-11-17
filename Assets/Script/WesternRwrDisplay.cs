using UnityEngine;

namespace WarThunderClone
{
    internal sealed class WesternRwrDisplay : MonoBehaviour
    {
        [Header("Presentation"), SerializeField] private RectTransform threatRoot = null;
        [SerializeField] private RwrThreatIcon threatPrefab = null;
        private WesternRwrSymbology _symbology;

        internal void Initialize(WesternRwrSymbology symbology) => _symbology = symbology;

        internal RwrThreatIcon CreateThreat()
        {
            RwrThreatIcon threat = Instantiate(threatPrefab, threatRoot);
            threat.SetSymbology(_symbology);
            return threat;
        }
    }
}