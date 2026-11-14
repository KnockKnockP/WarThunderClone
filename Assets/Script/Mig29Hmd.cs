using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Mig29Hmd : AircraftHmd
    {
        [Header("R-73"), SerializeField] private Sprite prelockSprite;
        [SerializeField] private Sprite postlockSprite;
        private IrSeeker _slavedSeeker;
        protected override bool CanActivate => Aircraft.SelectedWeapon == WeaponType.R_73 && Aircraft.GetNextWeapon() is R73Script;

        protected override void UpdateDisplay(bool active)
        {
            IrMissile missile = active ? Aircraft.GetNextWeapon() as IrMissile : null;
            IrSeeker seeker = missile != null ? missile.Seeker : null;
            if (_slavedSeeker != seeker)
            {
                if (_slavedSeeker != null)
                    _slavedSeeker.SlavedDirection = null;
                _slavedSeeker = seeker;
            }

            if (seeker == null)
                return;

            seeker.SlavedDirection = ViewDirection;
            Reticle.sprite = seeker.HasIrSource ? postlockSprite : prelockSprite;
        }
    }
}