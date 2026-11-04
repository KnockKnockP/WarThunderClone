using UnityEngine;

namespace WarThunderClone
{
    internal sealed class IrSeeker : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Transform _transform;

        //Degrees
        [Header("Seeker"), Min(0f), SerializeField] private float fov = 50f;
        [SerializeField] private IrBand irBand = IrBand.MWIR;
        //W/m^2
        [SerializeField] private float minimumIntensity = 0.00000015f;

        private void Update()
        {
            Vector3 origin = _transform.position;
            int detectedCount = 0;

            float halfFov = fov * 0.5f;
            foreach (IrSource irSource in FindObjectsByType<IrSource>())
            {
                if (!irSource.isActiveAndEnabled)
                    continue;

                Vector3 toSource = irSource.transform.position - origin;
                float distanceSquared = toSource.sqrMagnitude, angle = Vector3.Angle(_transform.forward, toSource);
                if (angle > halfFov)
                    continue;

                float intensity = irSource.GetCurrentIntensity(irBand, origin), signal = intensity / distanceSquared;
                if (signal < minimumIntensity)
                    continue;

                Debug.Log($"IR candidate: {irSource.name}, " +
                          $"distance={Mathf.Sqrt(distanceSquared):F1} m, " +
                          $"angle={angle:F1}°, signal={signal}", irSource);

                detectedCount++;
            }

            Debug.Log($"IR scan: {detectedCount} candidates inside cone.", this);
        }
    }
}