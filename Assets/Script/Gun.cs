using System;
using UnityEngine;

namespace WarThunderClone
{
    internal class Gun : WeaponScript
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Bullet bulletPrefab;

        [Header("Parameters"), Min(1f), SerializeField] private float roundsPerMinute = 600f;
        [Min(0f), SerializeField] private float damage = 10f;

        //m/s
        [Min(1f), SerializeField] private float muzzleSpeed = 1000f;

        private double _nextShootTime;

        internal bool IsFiring { get; private set; }
        internal override int Ammo => int.MaxValue;
        internal Transform MuzzlePoint => muzzlePoint;
        internal float MuzzleSpeed => muzzleSpeed;

        internal Vector3 MuzzleVelocity => muzzlePoint.forward * muzzleSpeed + rigidbody.GetPointVelocity(muzzlePoint.position);

        protected virtual bool CanFire => isActiveAndEnabled;

        private void FixedUpdate() => FireShots(true);

        internal override void FireWeaponStart()
        {
            if (IsFiring || !CanFire)
                return;

            IsFiring = true;

            double now = Time.fixedTimeAsDouble;
            _nextShootTime = Math.Max(_nextShootTime, now);

            FireShots(true);
        }

        internal override void FireWeaponStop()
        {
            FireShots(false);
            IsFiring = false;
        }

        private void FireShots(bool includeEnd)
        {
            double interval = 60d / Mathf.Max(1f, roundsPerMinute);
            while (IsFiring && (_nextShootTime < Time.fixedTimeAsDouble || (includeEnd && _nextShootTime == Time.fixedTimeAsDouble)))
            {
                if (!CanFire || !TryConsumeAmmo())
                {
                    IsFiring = false;
                    return;
                }

                _nextShootTime += interval;

                FireShot();

                if (!CanFire)
                    IsFiring = false;
            }
        }

        private void FireShot()
        {
            Bullet bullet = Instantiate(bulletPrefab,
                                        muzzlePoint.position,
                                        muzzlePoint.rotation);
            bullet.Initialize(MuzzleVelocity,
                              damage,
                              Owner != null ? Owner : transform);
        }

        protected virtual bool TryConsumeAmmo() => true;
        
        internal bool TryGetImpactPoint(out Vector3 impactPoint)
        {
            int mask = Physics.AllLayers & ~(1 << bulletPrefab.gameObject.layer);
            return Ballistics.TryPredictImpact(muzzlePoint.position,
                                               MuzzleVelocity,
                                               0f,
                                               bulletPrefab.LifeTime,
                                               mask,
                                               Owner != null ? Owner : transform,
                                               out impactPoint);
        }

        private void OnDisable() => IsFiring = false;
    }
}