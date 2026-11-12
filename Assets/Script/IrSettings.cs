using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal struct IrSettings
    {
        //W/sr
        [SerializeField] private float minimum, maximum;
        [SerializeField] private float frontMinimumMultiplier, aspectExponent;
        internal float Minimum
        {
            get => minimum;
            set => minimum = value;
        }
        internal float Maximum
        {
            get => maximum;
            set => maximum = value;
        }
        internal float FrontMinimumMultiplier
        {
            get => frontMinimumMultiplier;
            set => frontMinimumMultiplier = value;
        }
        internal float AspectExponent
        {
            get => aspectExponent;
            set => aspectExponent = value;
        }
    }
}