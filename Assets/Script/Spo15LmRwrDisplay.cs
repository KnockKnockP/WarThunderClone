using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class Spo15LmRwrDisplay : MonoBehaviour
    {
        [Header("Indicators"), SerializeField] private Image lockIndicator = null;
        [SerializeField] private Image upperIndicator = null, lowerIndicator = null;
        [SerializeField] private Image[] signalSegments = null, azimuthIndicators = null;
        [SerializeField] private TMP_Text[] azimuthCodes = null;

        [Header("Colors"), SerializeField] private Color yellow = new(1f,
                                                                      0.78f,
                                                                      0.03f);
        [SerializeField] private Color red = new(1f,
                                                 0.08f,
                                                 0.04f), unlit = new(0.12f,
                                                                     0.13f,
                                                                     0.12f);
        private Spo15LmRwrReceiver _receiver;

        private void LateUpdate() => UpdateIndicators();

        internal void Initialize(Spo15LmRwrReceiver receiver)
        {
            _receiver = receiver;
            UpdateIndicators();
        }

        private void UpdateIndicators()
        {
            RwrContact primary = _receiver.PrimaryThreat;
            int mask = primary != null ? Spo15LmRwrReceiver.GetAzimuthMask(primary.Direction.x) : 0, strength = primary != null ? _receiver.GetSignalStrength(primary) : 0;
            string code = primary is { Assessment: { Identified: true } } ? primary.Assessment.Code : "?";
            
            lockIndicator.color = primary != null && primary.Assessment.State != RwrThreatState.Search ? red : unlit;
            upperIndicator.color = primary != null && _receiver.HasUpperIndication(primary) ? yellow : unlit;
            lowerIndicator.color = primary != null && _receiver.HasLowerIndication(primary) ? yellow : unlit;
            
            for (int i = 0; i < signalSegments.Length; i++)
                signalSegments[i].color = i < strength ? yellow : unlit;
            
            for (int i = 0; i < azimuthIndicators.Length; i++)
            {
                bool lit = (mask & (1 << i)) != 0;
                azimuthIndicators[i].color = lit ? yellow : unlit;
                azimuthCodes[i].text = lit ? code : string.Empty;
            }
        }
    }
}