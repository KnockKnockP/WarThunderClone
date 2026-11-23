using UnityEngine;

namespace WarThunderClone
{
    internal sealed class BulletImpactEffect : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private GameObject hardSurfaceEffect = null;
        [SerializeField] private GameObject terrainEffect = null;

        [Header("Lifetime"), Min(0.1f), SerializeField] private float lifeTime = 1.2f;
        private Vector3 _surfaceVelocity;

        private void Awake() => Destroy(gameObject, lifeTime);
        
        private void Update() => transform.position += _surfaceVelocity * Time.deltaTime;

        internal void Spawn(Collision collision, float scale)
        {
            ContactPoint contact = collision.GetContact(0);
            BulletImpactEffect effect = Instantiate(this,
                                                    contact.point,
                                                    Quaternion.FromToRotation(Vector3.forward, contact.normal));
            effect.transform.localScale *= scale;
            effect._surfaceVelocity = collision.rigidbody != null ? collision.rigidbody.GetPointVelocity(contact.point) : Vector3.zero;

            bool terrain = collision.collider is TerrainCollider;
            effect.hardSurfaceEffect.SetActive(!terrain);
            effect.terrainEffect.SetActive(terrain);
        }
    }
}