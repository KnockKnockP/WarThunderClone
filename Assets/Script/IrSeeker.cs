using UnityEngine;

namespace WarThunderClone
{
    internal sealed class IrSeeker : MonoBehaviour
    {
        private const float FovNarrowingMargin = 0.9f;

        [Header("Dependencies"),  SerializeField] private Transform _transform = null;
        [SerializeField] private Missile missile = null;

        //Degrees
        [Header("Seeker"), Range(0.01f, 179f), SerializeField] private float fov = 3.5f;
        [Range(0.01f, 179f), SerializeField] private float foR = 80f;
        [Min(0f), SerializeField] private float gimbalSpeed = 20f;
        [SerializeField] private IrBand irBand = IrBand.Mwir;
        //W/m^2
        [Min(0f), SerializeField] private float minimumIntensity = 0.00000035f;

        [Header("Atmospheric Transmission"), Min(0f), SerializeField] private float atmosphericExtinction = 0.1f;

        [Header("Collision"), SerializeField] private LayerMask blockingMask = default;

        [Header("IRCCM"), SerializeField] private bool useFovGatingIrccm = false;
        [Range(0.01f, 179f), SerializeField] private float postLaunchFov = 0.75f;
        private bool _fovNarrowed;
        private float ActiveFov
        {
            get
            {
                bool useNarrowFov = useFovGatingIrccm &&
                                    missile.Launched &&
                                    _fovNarrowed;
                return useNarrowFov ? postLaunchFov : fov;
            }
        }

        //s
        [Header("Tracking"), Min(0f), SerializeField] private float trackingResponseTime = 0.05f;
        private Vector3 _trackedDirection;

        private Vector3 GimbalDirectionOffset { get; set; }
        private Vector3 _worldSeekerDirection;
        private Vector3 PredictedIrSourceDirection { get; set; }
        private IrSource TrackedSource { get; set; }
        internal bool HasIrSource => TrackedSource != null;
        internal Vector3 IrSourceDirection { get; private set; }
        //radians/s
        internal Vector3 IrSourceAngularVelocity { get; private set; }
        internal Vector3? SlavedDirection { private get; set; }

        private static Vector3 RotateDirectionTowards(Vector3 current,
                                                      Vector3 target,
                                                      float maximumAngle)
        {
            float angle = GetAngle(current, target);
            return angle > 0f ? Vector3.Slerp(current,
                                              target,
                                              Mathf.Min(1f, maximumAngle / angle)) : current;
        }

        private static float GetAngle(Vector3 current, Vector3 target) => Mathf.Atan2(Vector3.Cross(current, target).magnitude, Vector3.Dot(current, target));

        internal bool IsTracking(Transform target)
        {
            bool hasActiveSource = HasIrSource && TrackedSource.isActiveAndEnabled;
            return hasActiveSource && TrackedSource.transform.IsChildOf(target);
        }

        internal void Simulate()
        {
            //TODO: This code lacks background / seeker noise.
            GimbalDirectionOffset = GetLocalGimbalDirection() - Vector3.forward;

            bool hadIrSource = HasIrSource;
            UpdatePrediction();
            UpdateSeeker();
            TryNarrowFov(hadIrSource);
            
            UpdateTrack(hadIrSource);
            UpdatePrediction();
            
            UpdateGimbal();

            _worldSeekerDirection = _transform.rotation * (Vector3.forward + GimbalDirectionOffset).normalized;
        }

        private Vector3 GetLocalGimbalDirection()
        {
            Vector3 direction = _worldSeekerDirection.sqrMagnitude > 0f ? Quaternion.Inverse(_transform.rotation) * _worldSeekerDirection : (Vector3.forward + GimbalDirectionOffset).normalized;
            return RotateDirectionTowards(Vector3.forward,
                                          direction,
                                          foR * 0.5f * Mathf.Deg2Rad);
        }

        private void UpdatePrediction()
        {
            float angularSpeed = IrSourceAngularVelocity.magnitude;
            PredictedIrSourceDirection = angularSpeed > 0f ? Quaternion.AngleAxis(angularSpeed * Time.deltaTime * Mathf.Rad2Deg, IrSourceAngularVelocity / angularSpeed) * _trackedDirection : _trackedDirection;
        }

        private void UpdateSeeker()
        {
            float halfFov = ActiveFov * 0.5f * Mathf.Deg2Rad,
                  candidateIntensity = 0f,
                  candidateError = float.PositiveInfinity;
            IrSource candidate = null;
            Vector3 origin = _transform.position, direction = Vector3.zero;
            foreach (IrSource irSource in FindObjectsByType<IrSource>())
            {
                if (!irSource.isActiveAndEnabled)
                    continue;

                Vector3 toSource = irSource.transform.position - origin;
                float distanceSquared = toSource.sqrMagnitude, angle = GetAngle(_transform.rotation * (Vector3.forward + GimbalDirectionOffset).normalized, toSource);
                if (angle > halfFov || distanceSquared == 0f)
                    continue;

                float predictionError = HasIrSource ? GetAngle(PredictedIrSourceDirection, toSource) : 0f;
                if (HasIrSource && predictionError > halfFov)
                    continue;

                float intensity = irSource.GetCurrentIntensity(irBand, origin),
                      transmission = Atmosphere.GetIrTransmission(origin, irSource.transform.position, atmosphericExtinction),
                      signal = intensity / distanceSquared * transmission;
                if (signal < minimumIntensity)
                    continue;

                float distance = Mathf.Sqrt(distanceSquared);
                if (Physics.Raycast(origin,
                                    toSource / distance,
                                    distance,
                                    blockingMask,
                                    QueryTriggerInteraction.Ignore))
                    continue;

                bool hasBetterPrediction = candidate == null || predictionError < candidateError, hasStrongerTiedSignal = predictionError == candidateError && signal > candidateIntensity;
                if (hasBetterPrediction || hasStrongerTiedSignal)
                {
                    candidate = irSource;
                    candidateIntensity = signal;
                    candidateError = predictionError;
                    direction = toSource;
                }
            }

            TrackedSource = candidate;
            IrSourceDirection = HasIrSource ? direction.normalized : Vector3.zero;
        }

        private void TryNarrowFov(bool hadIrSource)
        {
            bool canNarrowFov = !_fovNarrowed && useFovGatingIrccm;
            if (!canNarrowFov || !missile.Launched)
                return;

            bool hasContinuousTrack = hadIrSource && HasIrSource;
            if (!hasContinuousTrack)
                return;
            
            float halfFov = postLaunchFov * 0.5f * Mathf.Deg2Rad * FovNarrowingMargin;
            Vector3 seekerDirection = _transform.rotation * (Vector3.forward + GimbalDirectionOffset).normalized;
            
            if (GetAngle(seekerDirection, IrSourceDirection) > halfFov || GetAngle(PredictedIrSourceDirection, IrSourceDirection) > halfFov)
                return;

            _fovNarrowed = true;
        }

        private void UpdateTrack(bool hadIrSource)
        {
            if (!HasIrSource || !hadIrSource)
            {
                _trackedDirection = IrSourceDirection;
                IrSourceAngularVelocity = Vector3.zero;
                return;
            }
            
            float retention = trackingResponseTime > 0f ? Mathf.Exp(-Time.deltaTime / trackingResponseTime) : 0f,
                  directionGain = 1f - retention * retention,
                  rateGain = (1f - retention) * (1f - retention);
            Vector3 axis = Vector3.Cross(PredictedIrSourceDirection, IrSourceDirection);
            float sine = axis.magnitude, error = GetAngle(PredictedIrSourceDirection, IrSourceDirection);

            _trackedDirection = Vector3.Slerp(PredictedIrSourceDirection,
                                              IrSourceDirection,
                                              directionGain);
            if (sine > 0f)
                IrSourceAngularVelocity += axis / sine * (error * rateGain / Time.deltaTime);
            IrSourceAngularVelocity = Vector3.ProjectOnPlane(IrSourceAngularVelocity, _trackedDirection);
        }

        private void UpdateGimbal()
        {
            bool useSlavedDirection = !missile.Launched && SlavedDirection.HasValue;
            Vector3 direction;
            if (useSlavedDirection)
                direction = SlavedDirection.Value;
            else
                direction = HasIrSource ? PredictedIrSourceDirection : _transform.forward;

            Vector3 toSource = Quaternion.Inverse(_transform.rotation) * direction;
            Vector3 limitedGimbal = RotateDirectionTowards(Vector3.forward,
                                                           toSource,
                                                           foR * 0.5f * Mathf.Deg2Rad);

            GimbalDirectionOffset = RotateDirectionTowards((Vector3.forward + GimbalDirectionOffset).normalized,
                                                           limitedGimbal,
                                                           gimbalSpeed * Mathf.Deg2Rad * Time.deltaTime) - Vector3.forward;
        }
    }
}