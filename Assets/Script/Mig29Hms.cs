using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class Mig29Hms : AircraftHmd
    {
        [Header("HMS"), SerializeField] private Image reticle = null;
        [SerializeField] private Sprite prelockSprite = null;
        [SerializeField] private Sprite postlockSprite = null;
        [Min(0f), SerializeField] private float postlockScale = 1.26f;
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
            bool locked = seeker.HasIrSource;
            reticle.sprite = locked ? postlockSprite : prelockSprite;
            reticle.rectTransform.localScale = Vector3.one * (locked ? postlockScale : 1f);
        }
    }
}