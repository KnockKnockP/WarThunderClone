using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace WarThunderClone
{
    internal sealed class IrSeeker : MonoBehaviour
    {
        [Header("Dependencies"),  SerializeField] private Transform _transform;

        //Degrees
        [Header("Seeker"), Min(0f), SerializeField] private float fov = 3.5f;
        [Min(0f), SerializeField] private float foR = 80f,
        //Degrees/s
                                                gimbalSpeed = 20f;
        [SerializeField] private IrBand irBand = IrBand.MWIR;
        //W/m^2
        [SerializeField] private float minimumIntensity = 0.00000015f;

        [Header("Collision"), SerializeField] private LayerMask blockingMask;
        
        internal bool HasIrSource { get; private set; }
        internal Vector3 IrSourceDirection { get; private set; }
        //W/m^2
        internal float IrSourceIntensity { get; private set; }

        internal Vector3 GimbalDirectionOffset { get; private set; }

        private void Update()
        {
            //One thing to consider: this code lacks background / seeker noise.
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
                                    distance,
                                    blockingMask,
                                    QueryTriggerInteraction.Ignore))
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
            Vector3 toSource = HasIrSource ? Quaternion.Inverse(_transform.rotation) * IrSourceDirection : Vector3.forward, limitedGimbal = Vector3.RotateTowards(Vector3.forward,
                                                                                                                                                                  toSource,
                                                                                                                                                                  foR * 0.5f * Mathf.Deg2Rad,
                                                                                                                                                                  0f);

            GimbalDirectionOffset = Vector3.RotateTowards((Vector3.forward + GimbalDirectionOffset).normalized,
                                                          limitedGimbal,
                                                          gimbalSpeed * Mathf.Deg2Rad * Time.deltaTime,
                                                          0f) - Vector3.forward;
        }
        
#if UNITY_EDITOR
        [Header("Editor"), Min(0.1f), SerializeField] private float debugDistance = 10f;
        
        private void OnDrawGizmos()
        {
            if (_transform == null)
                return;

            Vector3 origin = _transform.position,
                    bodyDirection = _transform.forward,
                    seekerDirection = _transform.rotation * (Vector3.forward + GimbalDirectionOffset).normalized;
            float distance = Mathf.Max(0.1f, debugDistance),
                  gimbalRadius = distance * Mathf.Tan(Mathf.Clamp(foR * 0.5f,
                                                                  0f,
                                                                  89f) * Mathf.Deg2Rad),
                  seekerRadius = distance * Mathf.Tan(Mathf.Clamp(fov * 0.5f,
                                                                  0f, 
                                                                  89f) * Mathf.Deg2Rad);

            using (new Handles.DrawingScope(HasIrSource ? Color.red : Color.white))
            {
                Handles.DrawWireDisc(origin + bodyDirection * distance,
                                     bodyDirection,
                                     gimbalRadius);
                Handles.DrawWireDisc(origin + seekerDirection * distance,
                                     seekerDirection,
                                     seekerRadius);
            }
        }
#endif
    }
}