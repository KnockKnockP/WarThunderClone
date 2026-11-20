using System;
using UnityEngine;

namespace WarThunderClone
{
    internal class Gun : WeaponScript
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;
        [SerializeField] private Bullet bulletPrefab = null;
        private Vector3 MuzzleVelocity => muzzlePoint.forward * muzzleSpeed + rigidbody.GetPointVelocity(muzzlePoint.position);
        [SerializeField] private Transform muzzlePoint = null;
        internal Transform MuzzlePoint => muzzlePoint;

        [Header("Parameters"), Min(1f), SerializeField] private float roundsPerMinute = 600f;
        [Min(0f), SerializeField] private float damage = 10f;
        //m/s
        [Min(1f), SerializeField] private float muzzleSpeed = 1000f;
        internal float MuzzleSpeed => muzzleSpeed;
        
        private double _nextShootTime;
        private bool IsFiring { get; set; }
        protected virtual bool CanFire => isActiveAndEnabled;
        internal override int Ammo => int.MaxValue;

        //s
        [Header("Prediction"), Min(0.01f), SerializeField] private float fallbackPredictionTime = 1f;

        private void FixedUpdate() => FireShots(true);

        private void OnDisable() => IsFiring = false;

        private void FireShots(bool includeEnd)
        {
            double interval = 60d / roundsPerMinute;
            while (IsFiring)
            {
                bool shotOverdue = _nextShootTime < Time.fixedTimeAsDouble, shotAtIntervalEnd = !shotOverdue &&
                                                                                                includeEnd &&
                                                                                                _nextShootTime == Time.fixedTimeAsDouble;
                if (!shotOverdue && !shotAtIntervalEnd)
                    break;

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

        protected virtual bool TryConsumeAmmo() => true;

        private void FireShot()
        {
            Bullet bullet = Instantiate(bulletPrefab,
                                        muzzlePoint.position,
                                        muzzlePoint.rotation);
            bullet.Initialize(MuzzleVelocity,
                              damage,
                              Owner != null ? Owner : transform);
        }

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

        internal Vector3 GetPredictionPoint()
        {
            Vector3 velocity = MuzzleVelocity;
            bool hasImpact = Ballistics.TryPredictImpact(muzzlePoint.position,
                                                         velocity,
                                                         0f,
                                                         bulletPrefab.LifeTime,
                                                         Physics.AllLayers & ~(1 << bulletPrefab.gameObject.layer),
                                                         Owner != null ? Owner : transform,
                                                         out Vector3 impactPoint);
            if (hasImpact)
                return impactPoint;
            
            return muzzlePoint.position + velocity * fallbackPredictionTime + Physics.gravity * (fallbackPredictionTime * fallbackPredictionTime * 0.5f);
        }
    }
}