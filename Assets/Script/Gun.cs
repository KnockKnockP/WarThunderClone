using System;
using UnityEngine;

namespace WarThunderClone
{
    [RequireComponent(typeof(IHealth))]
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

        internal Vector3 GetBulletPosition(float time) => muzzlePoint.position + MuzzleVelocity * time + Physics.gravity * (0.5f * time * time);

        protected virtual bool CanFire => isActiveAndEnabled;

        private void FixedUpdate() => FireShots(true);
        
        internal Vector3 TryGetImpactPoint()
        {
            Vector3 previous = muzzlePoint.position, point = previous;
            int mask = Physics.AllLayers & ~(1 << bulletPrefab.gameObject.layer);
            for (float time = 0f; time < bulletPrefab.LifeTime; time = Mathf.Min(time + 0.1f, bulletPrefab.LifeTime))
            {
                point = GetBulletPosition(time);
                Vector3 direction = point - previous;
                RaycastHit closest = default;
                bool hasHit = false;
                foreach (RaycastHit hit in Physics.SphereCastAll(previous,
                                                                 bulletPrefab.Radius,
                                                                 direction.normalized,
                                                                 direction.magnitude,
                                                                 mask,
                                                                 QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.transform.IsChildOf(transform) || (hasHit && hit.distance >= closest.distance))
                        continue;

                    closest = hit;
                    hasHit = true;
                }

                if (hasHit)
                    return closest.point;

                previous = point;
            }
            return point;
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

        private void OnDisable() => IsFiring = false;
    }
}