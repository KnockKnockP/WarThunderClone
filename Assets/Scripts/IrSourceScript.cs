using System;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class IrSourceScript : MonoBehaviour
    {
        [Serializable]
        private struct IrSettings
        {
            //W/sr
            public float minimum, maximum;

            public float frontMinimumMultiplier, aspectExponent;
        }

        [Header("Intensity"), SerializeField] private IrSettings swir = new()
        {
            minimum = 180f,
            maximum = 1200f,
            frontMinimumMultiplier = 0.01f,
            aspectExponent = 6f 
        };
        [SerializeField] private IrSettings mwir = new()
        {
            minimum = 700f,
            maximum = 2050f,
            frontMinimumMultiplier = 0.1f,
            aspectExponent = 1f
        },
                                            lwir = new()
        { 
            minimum = 400f,
            maximum = 500f,
            frontMinimumMultiplier = 0.5f,
            aspectExponent = 0.5f
        };
        
        internal float Level { get; set; }

        internal float GetCurrentIntensity(IrBand irBand, Vector3 seekerPosition)
        {
            IrSettings irSettings = irBand switch
            {
                IrBand.SWIR => swir,
                IrBand.MWIR => mwir,
                _ => lwir
            };
            float aspect = (Vector3.Dot(transform.forward, (seekerPosition - transform.position).normalized) + 1f) * 0.5f;
            
            return Mathf.Lerp(irSettings.minimum,
                              irSettings.maximum,
                              Level) * Mathf.Lerp(irSettings.frontMinimumMultiplier,
                                                  1f,
                                                  Mathf.Pow(aspect, irSettings.aspectExponent));
        }
    }
}