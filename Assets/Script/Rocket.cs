using UnityEngine;
using UnityEngine.Serialization;

namespace WarThunderClone
{
    internal class Rocket : WeaponScript
    {
        [Header("Dependencies"), SerializeField] protected AeroBody aeroBody = null;

        [SerializeField] private RocketMotor rocketMotor = null;
        [Header("Infrared"), SerializeField] private IrSource motorIrSource = null;
        protected float MotorThrust { get; private set; }
        internal override int Ammo => rocketMotor.Ignited ? 0 : 1;

        [Header("Effects"), SerializeField] private ParticleSystem motorPlume = null;
        [SerializeField] private ParticleSystem smokeTrail = null;
        [FormerlySerializedAs("plumeSizeMultiplier"), Min(0.1f), SerializeField] private float plumeSize = 1.8f;
        [FormerlySerializedAs("trailSizeMultiplier"), Min(0.1f), SerializeField] private float trailSize = 2.5f;
        private bool _motorEffectsActive;
        private Transform _smokeOrigin;

        private static void SetEmission(ParticleSystem particles, bool emitting)
        {
            if (particles == null)
                return;

            if (emitting)
                particles.Play(true);
            else
                particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private static void ScaleParticles(ParticleSystem particles, float multiplier)
        {
            if (particles == null)
                return;

            ParticleSystem.MainModule settings = particles.main;
            settings.startSizeMultiplier *= multiplier;
        }

        private void Awake()
        {
            UpdateMotorIrSource();
            ScaleParticles(motorPlume, plumeSize);
            ScaleParticles(smokeTrail, trailSize);
        }

        private void FixedUpdate()
        {
            MotorThrust = rocketMotor.Simulate();
            UpdateMotorIrSource();
            UpdateMotorEffects();
            UpdateFlightControls();

            if (!rocketMotor.Ignited)
                return;

            aeroBody.Simulate(MotorThrust);
        }

        private void LateUpdate()
        {
            if (_motorEffectsActive)
                smokeTrail.transform.SetPositionAndRotation(_smokeOrigin.position, _smokeOrigin.rotation);
        }

        private void OnDestroy() => SetEmission(smokeTrail, false);

        private void UpdateMotorIrSource()
        {
            float level = rocketMotor.Thrust > 0f ? Mathf.Clamp01(MotorThrust / rocketMotor.Thrust) : 0f;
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

        protected virtual void UpdateFlightControls() => aeroBody.Throttle = aeroBody.PitchG = aeroBody.YawG = aeroBody.RollRate = 0f;

        internal override void FireWeaponStart() => IgniteMotor();

        private void IgniteMotor() => rocketMotor.Ignite();
    }
}