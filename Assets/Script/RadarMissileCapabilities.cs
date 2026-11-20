using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RadarMissileCapabilities : MonoBehaviour
    {
        [SerializeField] private RadarSeekerMode seekerMode = RadarSeekerMode.SemiActive;
        [SerializeField] private bool showLinkCountdown = false;

        internal RadarSeekerMode SeekerMode => seekerMode;
        internal bool ShowLinkCountdown => showLinkCountdown;
    }
}