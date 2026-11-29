using UnityEngine;

namespace WarThunderClone
{
    internal sealed class F15Hmd : AircraftHmd
    {
        [SerializeField] private F15HUD symbology = null;
        protected override bool CanActivate => true;

        internal override void Initialize(AircraftScript aircraft)
        {
            base.Initialize(aircraft);
            symbology.Initialize(aircraft, null);
        }

        protected override void UpdateDisplay(bool active)
        {
            if (active)
                symbology.RefreshDisplay();
        }
    }
}