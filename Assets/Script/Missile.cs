using UnityEngine;

namespace WarThunderClone
{
    internal class Missile : Rocket
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody;
        
        //s
        [Header("Guidance"), Min(0f), SerializeField] private float guidanceDelay = 0.4f;
        
        [Header("Proximity Fuze"), Min(0f), SerializeField] private float proximityFuzeDelay = 1.8f;
        //m
        [Min(0f), SerializeField] private float proximityFuzeRadius = 9f;

        [SerializeField] private LayerMask proximityFuzeLayer;
        
        [Header("Proportional Navigation"), Min(0f), SerializeField] protected float pnValue = 3f;

        private float _launchTime;

        internal bool Launched { get; private set; }

        internal override void FireWeaponStart() => Launch();

        internal void Launch()
        {
            if (Launched)
                return;

            Launched = true;
            _launchTime = Time.time;
            rigidbody.isKinematic = false;
            
            base.FireWeaponStart();
        }

        protected sealed override void UpdateFlightControls()
        {
            base.UpdateFlightControls();
            
            UpdateSensor();

            if (!Launched)
                return;

            float elapsed = Time.time - _launchTime;
            if (elapsed >= proximityFuzeDelay)
            {
                foreach (Collider collider in Physics.OverlapSphere(transform.position,
                                                                    proximityFuzeRadius,
                                                                    proximityFuzeLayer,
                                                                    QueryTriggerInteraction.Ignore))
                {
                    if (collider.transform.IsChildOf(transform) || collider.transform.IsChildOf(Owner))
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

        private void Detonate()
        {
            Debug.Log("Proxy fuze.");
            
            enabled = false;
            Destroy(gameObject);
        }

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
    }
}