using UnityEngine;
using UnityEngine.Rendering;

namespace WarThunderClone
{
    internal sealed class BulletTracer : MonoBehaviour
    {
        [Header("Appearance"), SerializeField] private Material glowMaterial = null;
        [Min(0.01f), SerializeField] private float coreWidth = 0.045f;
        [Min(0.1f), SerializeField] private float maxLength = 4f;
        [Min(0.001f), SerializeField] private float exposureTime = 0.004f;

        private Rigidbody _body;
        private LineRenderer _core, _glow;
        private Vector3 _previousPosition;
        private float _distanceTravelled;

        private static Gradient CreateGradient(Color tail,
                                               Color head,
                                               float opacity)
        {
            Gradient gradient = new();
            gradient.SetKeys(new[] { new GradientColorKey(tail, 0f), new GradientColorKey(head, 0.8f) },
                             new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(opacity * 0.5f, 0.35f), new GradientAlphaKey(opacity, 1f) });
            return gradient;
        }

        private static void SetStreak(LineRenderer line,
                                      Vector3 head,
                                      Vector3 direction,
                                      float length)
        {
            for (int i = 0; i < line.positionCount; i++)
                line.SetPosition(i, head - direction * (length * (1f - i / (float)(line.positionCount - 1))));
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _previousPosition = transform.position;
            _core = CreateStreak("Tracer core", coreWidth);
            _glow = CreateStreak("Tracer halo", coreWidth * 5f);

            // Gradient runs from the cool, fading tail to the white-hot projectile.
            _core.colorGradient = CreateGradient(new Color(1f,
                                                           0.18f,
                                                           0.025f),
                                                 new Color(1f,
                                                           0.92f,
                                                           0.8f),
                                                 0.9f);
            _glow.colorGradient = CreateGradient(new Color(1f,
                                                           0.055f,
                                                           0.005f),
                                                 new Color(1f,
                                                           0.35f,
                                                           0.06f),
                                                 0.45f);
            CreateHeadGlow();
        }

        private void LateUpdate()
        {
            Vector3 position = transform.position;
            _distanceTravelled += Vector3.Distance(position, _previousPosition);
            _previousPosition = position;

            Vector3 velocity = _body.linearVelocity;
            float speed = velocity.magnitude;
            Vector3 direction = speed > 0.01f ? velocity / speed : transform.forward;
            // A bounded exposure streak stays compact at every frame rate and never extends behind the muzzle.
            float length = Mathf.Min(maxLength, Mathf.Min(speed * exposureTime, _distanceTravelled + coreWidth));
            SetStreak(_glow,
                      position,
                      direction,
                      length);
            SetStreak(_core,
                      position,
                      direction,
                      length * 0.75f);
        }

        private LineRenderer CreateStreak(string effectName, float width)
        {
            GameObject effect = new(effectName);
            effect.layer = gameObject.layer;
            effect.transform.SetParent(transform, false);
            LineRenderer line = effect.AddComponent<LineRenderer>();
            line.sharedMaterial = glowMaterial;
            line.useWorldSpace = true;
            line.positionCount = 5;
            line.widthMultiplier = width;
            line.widthCurve = AnimationCurve.Linear(0f,
                                                    0.12f,
                                                    1f,
                                                    1f);
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.lightProbeUsage = LightProbeUsage.Off;
            line.reflectionProbeUsage = ReflectionProbeUsage.Off;
            for (int i = 0; i < line.positionCount; i++)
                line.SetPosition(i, transform.position);
            return line;
        }

        private void CreateHeadGlow()
        {
            // A billboard keeps the burning tracer visible when viewed along its flight path.
            GameObject head = new("Tracer head");
            head.layer = gameObject.layer;
            head.transform.SetParent(transform, false);
            ParticleSystem particles = head.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.startSpeed = 0f;
            main.startLifetime = GetComponent<Bullet>().LifeTime + 1f;
            main.startSize = coreWidth * 4f;
            main.startColor = new Color(1f,
                                        0.8f,
                                        0.5f,
                                        0.8f);
            main.maxParticles = 1;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;
            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = glowMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play();
            particles.Emit(1);
        }
    }
}