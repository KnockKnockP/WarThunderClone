using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Zsu232Script : MonoBehaviour, IHealth
    {
        [Header("Dependencies"), SerializeField] private Gun gun = null;
        [SerializeField] private Transform traversePivot = null, elevationPivot = null;
        [SerializeField] private Rigidbody rigidbody = null;

        private bool _isFiring;
        private float _nextFireTime;
        private float _currentHealth;

        public float MaxHealth => 100f;
        public float CurrentHealth
        {
            get => _currentHealth;
            set
            {
                _currentHealth = Mathf.Clamp(value,
                                            0f,
                                            MaxHealth);

                if (_currentHealth <= 0f)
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
            const int obstructionLayers = 1 << 3;
            Rigidbody target = GameManager.Instance.PlayerRigidbody;
            bool canEngage = TrackTarget(target.worldCenterOfMass,
                                         target.linearVelocity,
                                         Time.fixedDeltaTime) &&
                             !Physics.Linecast(gun.MuzzlePoint.position,
                                               target.worldCenterOfMass,
                                               obstructionLayers,
                                               QueryTriggerInteraction.Ignore);

            if (!canEngage)
            {
                if (_isFiring)
                    StopBurst();
                return;
            }

            if (Time.fixedTime < _nextFireTime)
                return;

            if (_isFiring)
            {
                StopBurst();
                return;
            }
            
            const float burstDuration = 0.6f;
            gun.FireWeaponStart();
            _isFiring = true;
            _nextFireTime = Time.fixedTime + burstDuration;
        }

        private void OnDisable()
        {
            gun.FireWeaponStop();

            _isFiring = false;
        }

        private void SetNewFiringTime()
        {
            const float fireInterval = 2.4f;
            _nextFireTime = Time.fixedTime + fireInterval;
        }

        private bool TrackTarget(Vector3 position,
                                 Vector3 velocity,
                                 float deltaTime)
        {
            const float maximumRange = 2500f, maximumAltitude = 1500f;
            Vector3 offset = position - gun.MuzzlePoint.position;
            bool inEnvelope = offset.sqrMagnitude <= maximumRange * maximumRange && position.y - transform.position.y <= maximumAltitude;
            if (!inEnvelope)
                return false;
            
            const float minimumElevation = -10f,
                        maximumElevation = 90f,
                        firingTolerance = 2f,
                        traverseSpeed = 60f, elevationSpeed = 40f;
            Vector3 direction = GetLeadDirection(offset, velocity - rigidbody.GetPointVelocity(gun.MuzzlePoint.position)), local = transform.InverseTransformDirection(direction);
            float desiredYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg,
                  desiredElevation = Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg,
                  yaw = Mathf.MoveTowardsAngle(traversePivot.localEulerAngles.y, desiredYaw, traverseSpeed * deltaTime),
                  currentElevation = -Mathf.DeltaAngle(0f, elevationPivot.localEulerAngles.x),
                  elevation = Mathf.MoveTowards(currentElevation, Mathf.Clamp(desiredElevation, minimumElevation, maximumElevation), elevationSpeed * deltaTime);

            traversePivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
            elevationPivot.localRotation = Quaternion.Euler(-elevation, 0f, 0f);
            return desiredElevation is >= minimumElevation and <= maximumElevation && Vector3.Angle(gun.MuzzlePoint.forward, direction) <= firingTolerance;
        }

        private void StopBurst()
        {
            gun.FireWeaponStop();
            _isFiring = false;
            SetNewFiringTime();
        }

        private Vector3 GetLeadDirection(Vector3 offset, Vector3 velocity)
        {
            float time = offset.magnitude / gun.MuzzleSpeed;

            const int maximumIterations = 10;
            for (int i = 0; i < maximumIterations; ++i)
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