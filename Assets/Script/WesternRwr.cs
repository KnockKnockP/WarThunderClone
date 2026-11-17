using UnityEngine;

namespace WarThunderClone
{
    internal sealed class WesternRwr : RwrReceiver
    {
        [Header("Presentation"), SerializeField] private WesternRwrDisplay displayPrefab = null;
        [SerializeField] private WesternRwrSymbology symbology = WesternRwrSymbology.DomainSymbols;

        internal WesternRwrDisplay CreateDisplay()
        {
            WesternRwrDisplay display = Instantiate(displayPrefab);
            display.Initialize(this, symbology);
            return display;
        }
    }
}