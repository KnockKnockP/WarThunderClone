using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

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
        private float ActiveFov => useFovGatingIrccm && missile.Launched && _fovNarrowed ? postLaunchFov : fov;

        //s
        [Header("Tracking"), Min(0f), SerializeField] private float trackingResponseTime = 0.05f;
        private Vector3 _trackedDirection;

        //W/m^2
        private float IrSourceIntensity { get; set; }
        private Vector3 GimbalDirectionOffset { get; set; }
        private Vector3 _worldSeekerDirection;
        internal bool HasIrSource { get; private set; }
        internal Vector3 IrSourceDirection { get; private set; }
        //radians/s
        internal Vector3 IrSourceAngularVelocity { get; private set; }
        internal Vector3 PredictedIrSourceDirection { get; private set; }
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

                if (candidate == null ||
                    predictionError < candidateError ||
                    (predictionError == candidateError && signal > candidateIntensity))
                {
                    candidate = irSource;
                    candidateIntensity = signal;
                    candidateError = predictionError;
                    direction = toSource;
                }
            }

            HasIrSource = candidate != null;
            IrSourceDirection = HasIrSource ? direction.normalized : Vector3.zero;
            IrSourceIntensity = HasIrSource ? candidateIntensity : 0f;
        }

        private void TryNarrowFov(bool hadIrSource)
        {
            if (_fovNarrowed ||
                !useFovGatingIrccm ||
                !missile.Launched ||
                !hadIrSource ||
                !HasIrSource)
                return;
            
            float halfFov = postLaunchFov * 0.5f * Mathf.Deg2Rad * FovNarrowingMargin;
            Vector3 seekerDirection = _transform.rotation * (Vector3.forward + GimbalDirectionOffset).normalized;
            
            if (GetAngle(seekerDirection, IrSourceDirection) > halfFov || GetAngle(PredictedIrSourceDirection, IrSourceDirection) > halfFov)
                return;

            _fovNarrowed = true;
        }

        private void UpdateTrack(bool hadIrSource)
        {
            if (!HasIrSource ||
                !hadIrSource ||
                Time.deltaTime <= 0f)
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
            Vector3 direction = !missile.Launched && SlavedDirection.HasValue ? SlavedDirection.Value : HasIrSource ? PredictedIrSourceDirection : _transform.forward,
                    toSource = Quaternion.Inverse(_transform.rotation) * direction,
                    limitedGimbal = RotateDirectionTowards(Vector3.forward,
                                                           toSource,
                                                           foR * 0.5f * Mathf.Deg2Rad);

            GimbalDirectionOffset = RotateDirectionTowards((Vector3.forward + GimbalDirectionOffset).normalized,
                                                           limitedGimbal,
                                                           gimbalSpeed * Mathf.Deg2Rad * Time.deltaTime) - Vector3.forward;
        }

#if UNITY_EDITOR
        [Header("Editor"), Min(0.1f), SerializeField] private float debugDistance = 10f;
        [SerializeField] private bool drawInGameView = true;
        [Min(0.001f), SerializeField] private float debugLineWidth = 0.05f;
        private LineRenderer[] _debugCircles;
        private Material _debugMaterial;

        private void LateUpdate()
        {
            if (!Application.isPlaying || !drawInGameView || _transform == null)
            {
                DestroyDebugCircles();
                return;
            }

            if (_debugCircles == null)
                CreateDebugCircles();

            UpdateDebugCircles();
        }

        private void OnDrawGizmos()
        {
            if (_transform == null)
                return;

            using (new Handles.DrawingScope(HasIrSource ? Color.red : Color.white))
            {
                for (int i = 0; i < 2; i++)
                {
                    GetDebugCircle(i == 1, out Vector3 center, out Vector3 normal, out float radius);
                    Handles.DrawWireDisc(center, normal, radius);
                }
            }
        }

        private void OnDisable() => DestroyDebugCircles();

        private void OnDestroy() => DestroyDebugCircles();

        private void DestroyDebugCircles()
        {
            if (_debugCircles != null)
                foreach (LineRenderer line in _debugCircles)
                    if (line != null)
                    {
                        if (Application.isPlaying) Destroy(line.gameObject);
                        else DestroyImmediate(line.gameObject);
                    }
            _debugCircles = null;
            if (_debugMaterial != null)
            {
                if (Application.isPlaying) Destroy(_debugMaterial);
                else DestroyImmediate(_debugMaterial);
            }
            _debugMaterial = null;
        }

        private void CreateDebugCircles()
        {
            _debugMaterial = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
            _debugMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _debugMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _debugMaterial.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            _debugMaterial.SetInt("_ZWrite", 0);
            _debugMaterial.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            _debugMaterial.renderQueue = 4000;
            _debugCircles = new LineRenderer[2];
            for (int i = 0; i < _debugCircles.Length; i++)
            {
                var circle = new GameObject(i == 0 ? "Gimbal debug circle" : "Seeker debug circle") { hideFlags = HideFlags.HideAndDontSave };
                circle.transform.SetParent(_transform, false);
                LineRenderer line = circle.AddComponent<LineRenderer>();
                line.sharedMaterial = _debugMaterial;
                line.useWorldSpace = true;
                line.loop = true;
                line.positionCount = 96;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                _debugCircles[i] = line;
            }
        }

        private void UpdateDebugCircles()
        {
            for (int i = 0; i < _debugCircles.Length; i++)
            {
                LineRenderer line = _debugCircles[i];
                GetDebugCircle(i == 1, out Vector3 center, out Vector3 normal, out float radius);
                Quaternion rotation = Quaternion.FromToRotation(Vector3.forward, normal);
                line.startWidth = line.endWidth = debugLineWidth;
                line.startColor = line.endColor = HasIrSource ? Color.red : Color.white;
                for (int point = 0; point < line.positionCount; point++)
                {
                    float angle = point * (2f * Mathf.PI / line.positionCount);
                    line.SetPosition(point, center + rotation * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
                }
            }
        }

        private void GetDebugCircle(bool seeker, out Vector3 center, out Vector3 normal, out float radius)
        {
            float distance = Mathf.Max(0.1f, debugDistance), angle = seeker ? ActiveFov : foR;
            normal = seeker ? _transform.rotation * GetLocalGimbalDirection() : _transform.forward;
            center = _transform.position + normal * distance;
            radius = distance * Mathf.Tan(Mathf.Clamp(angle * 0.5f, 0f, 89f) * Mathf.Deg2Rad);
        }

#endif
    }
}