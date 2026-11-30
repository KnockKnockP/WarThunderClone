using System;
using UnityEngine;

namespace WarThunderClone
{
    internal abstract class Gun : WeaponScript
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;
        [SerializeField] private Bullet bulletPrefab = null;
        private Vector3 MuzzleVelocity => muzzlePoint.forward * MuzzleSpeed + rigidbody.GetPointVelocity(muzzlePoint.position);
        [SerializeField] private Transform muzzlePoint = null;
        [SerializeField] private Transform[] additionalMuzzlePoints = Array.Empty<Transform>();
        internal Transform MuzzlePoint => muzzlePoint;

        protected abstract float RoundsPerMinute { get; }
        protected abstract float Damage { get; }
        internal abstract float MuzzleSpeed { get; }
        
        private double _nextShootTime;
        private int _nextMuzzleIndex;
        private bool IsFiring { get; set; }
        protected virtual bool CanFire => isActiveAndEnabled;
        internal override int Ammo => int.MaxValue;

        private void FixedUpdate() => FireShots(true);

        private void OnDisable() => IsFiring = false;

        private void FireShots(bool includeEnd)
        {
            double interval = 60d / RoundsPerMinute;
            while (IsFiring)
            {
                bool shotOverdue = _nextShootTime < Time.fixedTimeAsDouble, shotAtIntervalEnd = !shotOverdue &&
                                                                                                includeEnd &&
                                                                                                _nextShootTime == Time.fixedTimeAsDouble;
                if (!shotOverdue && !shotAtIntervalEnd)
                    break;

                if (!CanFire)
                {
                    IsFiring = false;
                    return;
                }

                ConsumeAmmo();
                _nextShootTime += interval;

                FireShot();

                if (!CanFire)
                    IsFiring = false;
            }
        }

        protected virtual void ConsumeAmmo() {}

        //AI
        private void FireShot()
        {
            int muzzleCount = 1 + additionalMuzzlePoints.Length;
            Transform muzzle = _nextMuzzleIndex == 0 ? muzzlePoint : additionalMuzzlePoints[_nextMuzzleIndex - 1];
            _nextMuzzleIndex = (_nextMuzzleIndex + 1) % muzzleCount;
            
            Bullet bullet = Instantiate(bulletPrefab,
                                        muzzle.position,
                                        muzzle.rotation);
            Vector3 velocity = muzzle.forward * MuzzleSpeed + rigidbody.GetPointVelocity(muzzle.position);
            bullet.Initialize(velocity,
                              Damage,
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

        //AI
        internal Vector3 GetPredictionPoint()
        {
            Vector3 velocity = MuzzleVelocity;
            bool hasImpact = Ballistics.TryPredictImpact(muzzlePoint.position,
                                                         velocity,
                                                         0f,
                                                         Bullet.ProjectileLifetime,
                                                         Physics.AllLayers & ~(1 << bulletPrefab.gameObject.layer),
                                                         Owner != null ? Owner : transform,
                                                         out Vector3 impactPoint);
            if (hasImpact)
                return impactPoint;
            
            const float fallbackPredictionTime = 1f;
            return muzzlePoint.position + velocity * fallbackPredictionTime + Physics.gravity * (fallbackPredictionTime * fallbackPredictionTime * 0.5f);
        }
    }
}