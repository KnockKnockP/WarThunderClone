using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Alr67RwrReceiver : RwrReceiver
    {
        //F-14B: 360-degree azimuth; WT-derived +/-60-degree elevation fallback.
        [Header("Coverage"), SerializeField] private RwrCoverage coverage = new(0f,
                                                                             360f,
                                                                             60f);
        protected override RwrCoverage Coverage => coverage;
    }
}