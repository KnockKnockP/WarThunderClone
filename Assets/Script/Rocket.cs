using UnityEngine;

namespace WarThunderClone
{
    internal class Rocket : WeaponScript
    {
        [Header("Dependencies"), SerializeField] protected AeroBody aeroBody;
        [SerializeField] private RocketMotor rocketMotor;

        [Header("Infrared"), SerializeField] private IrSource motorIrSource;

        [Header("Effects"), SerializeField] private ParticleSystem motorPlume;
        [SerializeField] private ParticleSystem smokeTrail;

        private bool _motorEffectsActive;
        private Transform _smokeOrigin;

        protected float MotorThrust { get; private set; }

        internal override int Ammo => rocketMotor.Ignited ? 0 : 1;

        private void Awake() => UpdateMotorIrSource();
        
        private void LateUpdate()
        {
            if (_motorEffectsActive)
                smokeTrail.transform.SetPositionAndRotation(_smokeOrigin.position, _smokeOrigin.rotation);
        }

        protected virtual void FixedUpdate()
        {
            MotorThrust = rocketMotor.Simulate();
            UpdateMotorIrSource();
            UpdateMotorEffects();
            UpdateFlightControls();

            if (!rocketMotor.Ignited)
                return;

            aeroBody.Simulate(MotorThrust);
        }

        private void UpdateMotorIrSource()
        {
            float level = rocketMotor.thrust > 0f ? Mathf.Clamp01(MotorThrust / rocketMotor.thrust) : 0f;
            motorIrSource.Level = level;
            motorIrSource.enabled = level > 0f;
        }

        private void UpdateMotorEffects()
        {
            bool burning = MotorThrust > 0f;
            if (burning == _motorEffectsActive)
                return;

            _motorEffectsActive = burning;
            
            if (burning)
            {
                _smokeOrigin = smokeTrail.transform.parent;
                smokeTrail.transform.SetParent(null, true);
            }

            SetEmission(motorPlume, burning);
            SetEmission(smokeTrail, burning);
        }

        private static void SetEmission(ParticleSystem particles, bool emitting)
        {
            if (particles == null)
                return;
            
            if (emitting)
                particles.Play(true);
            else
                particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void IgniteMotor() => rocketMotor.Ignite();

        internal override void FireWeaponStart() => IgniteMotor();

        protected virtual void UpdateFlightControls() => aeroBody.Throttle = aeroBody.PitchG = aeroBody.YawG = aeroBody.RollRate = 0f;
        
        private void OnDestroy() => SetEmission(smokeTrail, false);
    }
}