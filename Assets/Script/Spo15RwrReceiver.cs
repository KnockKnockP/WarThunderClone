using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Spo15RwrReceiver : RwrReceiver
    {
        //MiG-29 9-12 SPO-15LM: 360-degree azimuth and +/-30-degree elevation.
        [Header("Coverage"), SerializeField] private RwrCoverage coverage = new(0f,
                                                                             360f,
                                                                             30f);
        protected override RwrCoverage Coverage => coverage;
    }
}