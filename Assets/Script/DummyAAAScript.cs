using UnityEngine;

namespace WarThunderClone
{
    [DefaultExecutionOrder(-10)]
    internal sealed class DummyAAAScript : MonoBehaviour, IHealth
    {
        [Header("Dependencies"), SerializeField] private Gun gun;
        [SerializeField] private Transform pivot;
        [SerializeField] private Rigidbody rigidbody;

        //s
        [Header("Burst"), SerializeField] private Vector2 fireInterval = new(1f, 1.5f);
        [Min(0.1f), SerializeField] private float burstDuration = 1f;

        [Header("Health"), Min(1f), SerializeField] private float maxHealth = 100f;

        private bool _isFiring;
        private double _nextFireTime;

        public float MaxHealth => maxHealth;

        private float currentHealth;
        public float CurrentHealth
        {
            get => currentHealth;
            set {
                currentHealth = Mathf.Clamp(value,
                                            0f,
                                            MaxHealth);

                if (currentHealth <= 0f)
                    Destroy(gameObject);
            }
        }

        private void Awake()
        {
            CurrentHealth = MaxHealth;
            SetNewFiringTime();
        }

        private void FixedUpdate()
        {
            if (Time.fixedTimeAsDouble < _nextFireTime)
                return;

            if (_isFiring)
            {
                gun.FireWeaponStop();
                _isFiring = false;

                SetNewFiringTime();
                return;
            }

            if (Aim())
            {
                gun.FireWeaponStart();
                _isFiring = true;

                _nextFireTime = Time.fixedTimeAsDouble + burstDuration;
            }
            else
                SetNewFiringTime();
        }

        private void SetNewFiringTime() => _nextFireTime = Time.fixedTimeAsDouble + Random.Range(fireInterval.x, fireInterval.y);

        //TODO: Make it return false if the target is outside of range or is friendly.
        private bool Aim()
        {
            GameManager manager = GameManager.Instance;
            Rigidbody target = manager.PlayerRigidbody;
            if (target == null)
                return false;

            Vector3 direction = GetLeadDirection(target.worldCenterOfMass - gun.MuzzlePoint.position, target.linearVelocity - rigidbody.GetPointVelocity(gun.MuzzlePoint.position));
            pivot.rotation = Quaternion.FromToRotation(gun.MuzzlePoint.forward, direction) * pivot.rotation;
            return true;
        }

        private Vector3 GetLeadDirection(Vector3 offset, Vector3 velocity)
        {
            float time = offset.magnitude / gun.MuzzleSpeed;
            for (int i = 0; i < 10; ++i)
            {
                Vector3 direction = offset + velocity * time - Physics.gravity * (0.5f * time * time);
                float distance = direction.magnitude;
                if (distance < 0.0001f)
                    break;

                float rate = Vector3.Dot(direction / distance, velocity - Physics.gravity * time) - gun.MuzzleSpeed;
                if (Mathf.Abs(rate) < 0.0001f)
                    break;

                time = Mathf.Max(0f, time - (distance - gun.MuzzleSpeed * time) / rate);
            }

            return offset + velocity * time - Physics.gravity * (0.5f * time * time);
        }
    }
}