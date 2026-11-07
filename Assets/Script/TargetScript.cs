using UnityEngine;

namespace WarThunderClone
{
    internal sealed class TargetScript : MonoBehaviour, IHealth
    {
        [Header("Health"), Min(0f), SerializeField] private float maxHealth = 100f;

        public float MaxHealth => maxHealth;
        
        private float _currentHealth;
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

        private void Awake() => CurrentHealth = MaxHealth;
    }
}