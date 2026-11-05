using UnityEngine;

namespace WarThunderClone
{
    internal sealed class IrSeeker : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Transform _transform;

        //Degrees
        [Header("Seeker"), Min(0f), SerializeField] private float fov = 3.5f, foR = 80f;
        [SerializeField] private IrBand irBand = IrBand.MWIR;
        //W/m^2
        [SerializeField] private float minimumIntensity = 0.00000015f;
        
        internal bool HasIrSource { get; private set; }
        internal Vector3 IrSourceDirection { get; private set; }
        //W/m^2
        internal float IrSourceIntensity { get; private set; }

        internal Vector3 GimbalDirectionOffset { get; private set; }

        private void Update()
        {
            //One thing to consider: background/seeker noise.
            UpdateSeeker();
            UpdateGimbal();
        }

        private void UpdateSeeker()
        {
            float halfFov = fov * 0.5f, candidateIntensity = 0f;
            IrSource candidate = null;
            Vector3 origin = _transform.position, direction = Vector3.zero;
            foreach (IrSource irSource in FindObjectsByType<IrSource>())
            {
                if (!irSource.isActiveAndEnabled)
                    continue;

                Vector3 toSource = irSource.transform.position - origin;
                float distanceSquared = toSource.sqrMagnitude, angle = Vector3.Angle(_transform.rotation * (Vector3.forward + GimbalDirectionOffset).normalized, toSource);
                if (angle > halfFov || distanceSquared == 0f)
                    continue;

                float intensity = irSource.GetCurrentIntensity(irBand, origin), signal = intensity / distanceSquared;
                if (signal < minimumIntensity)
                    continue;

                float distance = Mathf.Sqrt(distanceSquared);
                if (Physics.Raycast(origin,
                                    toSource / distance,
                                    out RaycastHit hit, distance) &&
                    hit.collider.GetComponentInParent<IrSource>() != irSource)
                    continue;
                
                if (candidate == null || signal > candidateIntensity)
                {
                    candidate = irSource;
                    candidateIntensity = signal;
                    direction = toSource;
                }
            }
            
            HasIrSource = candidate != null;
            IrSourceDirection = HasIrSource ? direction.normalized : Vector3.zero;
            IrSourceIntensity = HasIrSource ? candidateIntensity : 0f;
            
            Debug.Log($"Has: {HasIrSource}, Direction: {IrSourceDirection}, Intensity: {IrSourceIntensity}, Gimbal: {GimbalDirectionOffset}");
        }

        private void UpdateGimbal()
        {
            if (!HasIrSource)
            {
                GimbalDirectionOffset = Vector3.zero;
                return;
            }

            Vector3 toSource = Quaternion.Inverse(_transform.rotation) * IrSourceDirection, limitedGimbal = Vector3.RotateTowards(Vector3.forward,
                                                                                                                                  toSource,
                                                                                                                                  foR * 0.5f * Mathf.Deg2Rad,
                                                                                                                                  0f);
            GimbalDirectionOffset = limitedGimbal - Vector3.forward;
        }
    }
}