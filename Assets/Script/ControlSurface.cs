using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal struct ControlSurface
    {
        [SerializeField] private Transform pivot;
        internal Transform Pivot => pivot;
        
        [SerializeField] private Vector3 inputWeights;
        internal Vector3 InputWeights => inputWeights;
        
        [SerializeField] private float minimumAngle, maximumAngle;
        internal float MinimumAngle => minimumAngle;
        internal float MaximumAngle => maximumAngle;

        internal ControlSurface(Transform pivot, Vector3 inputWeights, float minimumAngle, float maximumAngle)
        {
            this.pivot = pivot;
            this.inputWeights = inputWeights;
            this.minimumAngle = minimumAngle;
            this.maximumAngle = maximumAngle;
        }
    }
}