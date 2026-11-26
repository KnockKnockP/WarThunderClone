using UnityEngine;

namespace WarThunderClone
{
    internal class Missile : Rocket
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;

        //s
        [Header("Guidance"), Min(0f), SerializeField] private float guidanceDelay = 0.4f;
        [Min(0f), SerializeField] private float lifetime = 0f;
        [Header("Proportional Navigation"), Min(0f), SerializeField] protected float pnValue = 3f;

        [Header("Proximity Fuze"), Min(0f), SerializeField] private float proximityFuzeDelay = 1.8f;
        //m
        [Min(0f), SerializeField] private float proximityFuzeRadius = 9f;
        [SerializeField] private LayerMask proximityFuzeLayer = default;

        [Header("Explosion"), SerializeField] private Explosion explosionPrefab = null;
        [Min(0f), SerializeField] private float blastRadius = 20f,
                                                blastDamage = 50f,
                                                explosionVisualScale = 5f;

        private float _launchTime;
        private bool _detonated;
        internal bool Launched { get; private set; }
        protected bool IsProximityFuzeArmed => Launched && Time.time - _launchTime >= proximityFuzeDelay;
        protected virtual bool IsImpactFuzeArmed => true;

        private void OnCollisionEnter(Collision _)
        {
            if (IsImpactFuzeArmed)
                Detonate();
        }

        private void Detonate()
        {
            if (_detonated)
                return;

            _detonated = true;

            explosionPrefab.Explode(transform.position,
                                    blastRadius,
                                    blastDamage,
                                    explosionVisualScale,
                                    false,
                                    this);
            Destroy(gameObject);
        }

        protected sealed override void UpdateFlightControls()
        {
            base.UpdateFlightControls();

            UpdateSensor();

            if (!Launched)
                return;

            float elapsed = Time.time - _launchTime;
            if (IsProximityFuzeArmed)
            {
                foreach (Collider collider in Physics.OverlapSphere(transform.position,
                                                                    proximityFuzeRadius,
                                                                    proximityFuzeLayer,
                                                                    QueryTriggerInteraction.Ignore))
                {
                    bool belongsToMissile = collider.transform.IsChildOf(transform);
                    if (belongsToMissile)
                        continue;

                    bool belongsToOwner = Owner != null && collider.transform.IsChildOf(Owner);
                    if (belongsToOwner)
                        continue;

                    Detonate();
                    return;
                }
            }

            if (elapsed >= guidanceDelay)
                UpdateGuidance();
        }

        protected virtual void UpdateSensor() {}

        protected virtual void UpdateGuidance() {}

        protected virtual void OnLaunched() {}

        protected void SetGuidanceAcceleration(Vector3 acceleration)
        {
            Vector3 velocity = aeroBody.Velocity;
            if (velocity.sqrMagnitude < 1f)
                return;

            Vector3 aerodynamicAcceleration = Vector3.ProjectOnPlane(acceleration - Physics.gravity - aeroBody.GetThrustAcceleration(MotorThrust), velocity.normalized), localAcceleration = aeroBody.transform.InverseTransformDirection(aerodynamicAcceleration);
            float gravity = Physics.gravity.magnitude;

            aeroBody.PitchG = localAcceleration.y / gravity;
            aeroBody.YawG = localAcceleration.x / gravity;
        }

        internal override void FireWeaponStart() => Launch();

        internal void Launch()
        {
            if (Launched)
                return;

            Launched = true;
            _launchTime = Time.time;
            rigidbody.isKinematic = false;
            if (lifetime > 0f)
                Destroy(gameObject, lifetime);

            base.FireWeaponStart();
            OnLaunched();
        }
    }
}