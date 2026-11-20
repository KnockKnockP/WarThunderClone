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
            float angle = SeekerTrackingMath.GetAngle(current, target);
            return angle > 0f ? Vector3.Slerp(current,
                                              target,
                                              Mathf.Min(1f, maximumAngle / angle)) : current;
        }

        internal bool IsTracking(Transform target)
        {
            bool hasActiveSource = HasIrSource && TrackedSource.isActiveAndEnabled;
            return hasActiveSource && TrackedSource.transform.IsChildOf(target);
        }

        internal void ReplaceTarget(Transform previous, IrSource[] replacements)
        {
            if (!HasIrSource || !TrackedSource.transform.IsChildOf(previous))
                return;

            IrSource replacement = null;
            float nearestDistanceSquared = float.PositiveInfinity;
            Vector3 previousPosition = TrackedSource.transform.position;
            foreach (IrSource source in replacements)
            {
                float distanceSquared = (source.transform.position - previousPosition).sqrMagnitude;
                if (!source.isActiveAndEnabled || distanceSquared >= nearestDistanceSquared)
                    continue;

                replacement = source;
                nearestDistanceSquared = distanceSquared;
            }

            if (replacement == null)
                return;
            
            Quaternion correction = Quaternion.FromToRotation(previousPosition - _transform.position, replacement.transform.position - _transform.position);
            _trackedDirection = correction * _trackedDirection;
            IrSourceDirection = correction * IrSourceDirection;
            PredictedIrSourceDirection = correction * PredictedIrSourceDirection;
            IrSourceAngularVelocity = correction * IrSourceAngularVelocity;
            
            Vector3 seekerDirection = _worldSeekerDirection.sqrMagnitude > 0f ? _worldSeekerDirection : _transform.rotation * (Vector3.forward + GimbalDirectionOffset).normalized;
            _worldSeekerDirection = correction * seekerDirection;
            
            GimbalDirectionOffset = Quaternion.Inverse(_transform.rotation) * _worldSeekerDirection - Vector3.forward;
            TrackedSource = replacement;
        }

        internal void Simulate()
        {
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

        private void UpdatePrediction() => PredictedIrSourceDirection = SeekerTrackingMath.PredictDirection(_trackedDirection,
                                                                                                            IrSourceAngularVelocity,
                                                                                                            Time.deltaTime);

        private void UpdateSeeker()
        {
            float halfFov = ActiveFov * 0.5f * Mathf.Deg2Rad,
                  candidateIntensity = 0f,
                  candidateError = float.PositiveInfinity;
            IrSource candidate = null;
            Vector3 origin = _transform.position, direction = Vector3.zero;
            foreach (IrSource irSource in IrSource.ActiveSources)
            {
                Vector3 toSource = irSource.transform.position - origin;
                float distanceSquared = toSource.sqrMagnitude, angle = SeekerTrackingMath.GetAngle(_transform.rotation * (Vector3.forward + GimbalDirectionOffset).normalized, toSource);
                if (angle > halfFov || distanceSquared == 0f)
                    continue;

                float predictionError = HasIrSource ? SeekerTrackingMath.GetAngle(PredictedIrSourceDirection, toSource) : 0f;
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
            
            if (SeekerTrackingMath.GetAngle(seekerDirection, IrSourceDirection) > halfFov || SeekerTrackingMath.GetAngle(PredictedIrSourceDirection, IrSourceDirection) > halfFov)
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
            
            (_trackedDirection, IrSourceAngularVelocity) = SeekerTrackingMath.FilterTrack(PredictedIrSourceDirection,
                                                                                          IrSourceDirection,
                                                                                          IrSourceAngularVelocity,
                                                                                          trackingResponseTime,
                                                                                          Time.deltaTime);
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