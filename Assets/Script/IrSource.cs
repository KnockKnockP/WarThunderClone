using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class IrSource : MonoBehaviour
    {
        private static readonly List<IrSource> Sources = new();
        internal static IReadOnlyList<IrSource> ActiveSources => Sources;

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
        internal float Level { private get; set; }

        private void OnEnable() => Sources.Add(this);

        private void OnDisable() => Sources.Remove(this);

        internal float GetCurrentIntensity(IrBand irBand, Vector3 seekerPosition)
        {
            IrSettings irSettings = irBand switch
            {
                IrBand.Swir => swir,
                IrBand.Mwir => mwir,
                _ => lwir
            };
            float aspect = Mathf.Clamp01((Vector3.Dot(transform.forward, (seekerPosition - transform.position).normalized) + 1f) * 0.5f);

            return Mathf.Lerp(irSettings.Minimum,
                              irSettings.Maximum,
                              Level) * Mathf.Lerp(irSettings.FrontMinimumMultiplier,
                                                  1f,
                                                  Mathf.Pow(aspect, irSettings.AspectExponent));
        }
    }
}