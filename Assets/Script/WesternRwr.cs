using UnityEngine;

namespace WarThunderClone
{
    internal sealed class WesternRwr : RwrReceiver
    {
        [Header("Presentation"), SerializeField] private WesternRwrSymbology symbology = WesternRwrSymbology.DomainSymbols;
        internal WesternRwrSymbology Symbology => symbology;
    }
}