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
        protected override bool CanActivate => Aircraft.SelectedWeapon is WeaponType.R_73 or WeaponType.R_27ER && Aircraft.GetNextWeapon() is Missile;

        protected override void UpdateDisplay(bool active)
        {
            if (!active)
                return;

            bool locked = Aircraft.SelectedWeapon switch
            {
                WeaponType.R_27ER => Aircraft.Radar.Mode == RadarMode.Stt && Aircraft.Radar.TryGetLaunchReturn(out _),
                _ => SlavedMissile != null && SlavedMissile.Seeker.HasIrSource
            };
            reticle.sprite = locked ? postlockSprite : prelockSprite;
            reticle.rectTransform.localScale = Vector3.one * (locked ? postlockScale : 1f);
        }
    }
}