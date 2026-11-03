using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    [RequireComponent(typeof(IHealth))]
    internal sealed class HealthBarOwnerScript : MonoBehaviour
    {
        [SerializeField] private Slider healthBarPrefab;
        [SerializeField] private Vector3 offset = new(0f, 5f, 0f);
        [Min(0f), SerializeField] private float scale = 0.001f;

        private IHealth _health;
        private Slider _healthBar;
        private Camera _camera;

        private void Awake()
        {
            _health = GetComponent<IHealth>();
            _healthBar = Instantiate(healthBarPrefab, transform);
            _camera = FindAnyObjectByType<Camera>();
        }

        private void LateUpdate()
        {
            _healthBar.value = _health.MaxHealth > 0f ? _health.CurrentHealth / _health.MaxHealth : 0f;

            _healthBar.transform.SetPositionAndRotation(transform.position + offset, _camera.transform.rotation);
            _healthBar.transform.localScale = Vector3.one * (Vector3.Distance(_camera.transform.position, _healthBar.transform.position) * scale);
        }
    }
}