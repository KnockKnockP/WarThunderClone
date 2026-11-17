using UnityEngine;

namespace WarThunderClone
{
    internal sealed class WesternRwr : RwrReceiver
    {
        [Header("Coverage"), SerializeField] private RwrCoverage coverage = new(0f,
                                                                                360f,
                                                                                60f);
        protected override RwrCoverage Coverage => coverage;

        [Header("Presentation"), SerializeField] private WesternRwrDisplay displayPrefab = null;
        [SerializeField] private WesternRwrSymbology symbology = WesternRwrSymbology.DomainSymbols;

        internal WesternRwrDisplay CreateDisplay()
        {
            WesternRwrDisplay display = Instantiate(displayPrefab);
            display.Initialize(symbology);
            return display;
        }
    }
}