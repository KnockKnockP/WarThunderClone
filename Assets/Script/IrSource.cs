using UnityEngine;

namespace WarThunderClone
{
    internal sealed class IrSource : MonoBehaviour
    {
        [Header("Intensity"), SerializeField] private IrSettings swir = new()
        {
            Minimum = 180f,
            Maximum = 1200f,
            FrontMinimumMultiplier = 0.01f,
            AspectExponent = 6f
        };
        [SerializeField] private IrSettings mwir = new()
        {
            Minimum = 700f,
            Maximum = 2050f,
            FrontMinimumMultiplier = 0.1f,
            AspectExponent = 1f
        },
                                            lwir = new()
        {
            Minimum = 400f,
            Maximum = 500f,
            FrontMinimumMultiplier = 0.5f,
            AspectExponent = 0.5f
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

            return Mathf.Lerp(irSettings.Minimum,
                              irSettings.Maximum,
                              Level) * Mathf.Lerp(irSettings.FrontMinimumMultiplier,
                                                  1f,
                                                  Mathf.Pow(aspect, irSettings.AspectExponent));
        }
    }
}