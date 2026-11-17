using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RadarReflectionSource : MonoBehaviour
    {
        private static readonly HashSet<RadarReflectionSource> Sources = new();
        internal static IReadOnlyCollection<RadarReflectionSource> ActiveSources => Sources;

        [Header("Dependencies"), SerializeField] private Rigidbody _rigidbody = null;
        [SerializeField] private RwrReceiver rwrReceiver = null;
        internal RwrReceiver Rwr => rwrReceiver;
        internal Vector3 Position => transform.position;
        internal Vector3 Velocity => _rigidbody != null ? _rigidbody.GetPointVelocity(Position) : Vector3.zero;

        [Header("IFF"), SerializeField] private Iff iff = Iff.Neutral;
        internal Iff Iff
        {
            get => iff;
            set => iff = value;
        }
        
        //m^2
        [Header("RCS"), Min(0f), SerializeField] private float frontRcs = 6f;
        [Min(0f), SerializeField] private float rearRcs = 5f,
                                                sideRcs = 20f,
                                                topRcs = 35f,
                                                bottomRcs = 45f;

        private void OnEnable() => Sources.Add(this);

        private void OnDisable() => Sources.Remove(this);

        internal bool MatchesIff(Iff iffToScanFor) => iff == Iff.Neutral || iff == iffToScanFor;

        internal float GetRadarCrossSection(Vector3 radarPosition)
        {
            Vector3 direction = transform.InverseTransformDirection(radarPosition - Position);
            float lengthSquared = direction.sqrMagnitude;
            if (lengthSquared == 0f)
                return 0f;

            float verticalRcs = direction.y >= 0f ? topRcs : bottomRcs, longitudinalRcs = direction.z >= 0f ? frontRcs : rearRcs;
            return (sideRcs * (direction.x * direction.x) +
                    verticalRcs * (direction.y * direction.y) +
                    longitudinalRcs * (direction.z * direction.z)) / lengthSquared;
        }
    }
}