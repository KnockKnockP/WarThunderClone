using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RadarMissileCapabilities : MonoBehaviour
    {
        [SerializeField] private RadarSeekerMode seekerMode;
        [SerializeField] private bool showLinkCountdown;

        internal RadarSeekerMode SeekerMode => seekerMode;
        internal bool ShowLinkCountdown => showLinkCountdown;
    }
}