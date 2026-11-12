using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace WarThunderClone
{
    internal sealed class IrSeeker : MonoBehaviour
    {
        [Header("Dependencies"),  SerializeField] private Transform _transform;
        [SerializeField] private Missile missile;

        //Degrees
        [Header("Seeker"), Min(0f), SerializeField] private float fov = 3.5f;
        [Min(0f), SerializeField] private float foR = 80f, gimbalSpeed = 20f;
        [SerializeField] private IrBand irBand = IrBand.Mwir;
        //W/m^2
        [Min(0f), SerializeField] private float minimumIntensity = 0.00000035f;

        [Header("Atmospheric Transmission"), Min(0f), SerializeField] private float atmosphericExtinction = 0.1f;

        [Header("Collision"), SerializeField] private LayerMask blockingMask;

        [Header("IRCCM"), SerializeField] private bool useFovGatingIrccm;
        [Min(0f), SerializeField] private float postLaunchFov = 0.75f;
        private float ActiveFov => useFovGatingIrccm && missile.Launched ? postLaunchFov : fov;

        //W/m^2
        private float IrSourceIntensity { get; set; }
        private Vector3 GimbalDirectionOffset { get; set; }
        private Vector3 _worldSeekerDirection;
        internal bool HasIrSource { get; private set; }
        internal Vector3 IrSourceDirection { get; private set; }
        //radians/s
        internal Vector3 IrSourceAngularVelocity { get; private set; }
        internal Vector3 PredictedIrSourceDirection { get; private set; }

        private static Vector3 RotateDirectionTowards(Vector3 current,
                                                      Vector3 target,
                                                      float maximumAngle)
        {
            float angle = Mathf.Atan2(Vector3.Cross(current, target).magnitude, Vector3.Dot(current, target));
            return angle > 0f ? Vector3.Slerp(current,
                                              target,
                                              Mathf.Min(1f, maximumAngle / angle)) : current;
        }

        internal void Simulate()
        {
            //TODO: This code lacks background / seeker noise.
            GimbalDirectionOffset = GetLocalGimbalDirection() - Vector3.forward;

            Vector3 previousDirection = IrSourceDirection;
            UpdateSeeker();
            UpdateAngularVelocity(previousDirection);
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

        private void UpdateSeeker()
        {
            float halfFov = ActiveFov * 0.5f, candidateIntensity = 0f;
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
        }

        private void UpdateAngularVelocity(Vector3 previousDirection)
        {
            IrSourceAngularVelocity = Vector3.zero;
            if (!HasIrSource ||
                previousDirection.sqrMagnitude == 0f ||
                Time.deltaTime <= 0f)
                return;

            Vector3 axis = Vector3.Cross(previousDirection, IrSourceDirection);
            float sine = axis.magnitude, cosine = Vector3.Dot(previousDirection, IrSourceDirection);
            if (sine > 0f)
                IrSourceAngularVelocity = axis / sine * (Mathf.Atan2(sine, cosine) / Time.deltaTime);
        }

        private void UpdatePrediction()
        {
            float angularSpeed = IrSourceAngularVelocity.magnitude;
            PredictedIrSourceDirection = angularSpeed > 0f ? Quaternion.AngleAxis(angularSpeed * Time.deltaTime * Mathf.Rad2Deg, IrSourceAngularVelocity / angularSpeed) * IrSourceDirection : IrSourceDirection;
        }

        private void UpdateGimbal()
        {
            Vector3 toSource = HasIrSource ? Quaternion.Inverse(_transform.rotation) * PredictedIrSourceDirection : Vector3.forward, limitedGimbal = RotateDirectionTowards(Vector3.forward,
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