using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal struct ControlSurface
    {
#pragma warning disable CS0649 // Unity deserialization populates these serialized fields.
        [SerializeField] private Transform pivot;
        internal Transform Pivot => pivot;
        
        [SerializeField] private Vector3 inputWeights;
        internal Vector3 InputWeights => inputWeights;
        
        [SerializeField] private float minimumAngle, maximumAngle;
        internal float MinimumAngle => minimumAngle;
        internal float MaximumAngle => maximumAngle;
#pragma warning restore CS0649
    }
}