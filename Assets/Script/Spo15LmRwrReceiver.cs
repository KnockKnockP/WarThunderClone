using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Spo15LmRwrReceiver : RwrReceiver
    {
        //TODO: We will make this detailed when we get to MiG-29
        [Range(1f, 90f), SerializeField] private float bearingResolution = 30f;

        internal override float GetReportedBearing(float bearing) => Mathf.Repeat(Mathf.Round(bearing / bearingResolution) * bearingResolution, 360f);
    }
}