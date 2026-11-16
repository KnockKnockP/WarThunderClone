using UnityEngine;

namespace WarThunderClone
{
    internal sealed class F14RwrDisplay : MonoBehaviour
    {
        [Header("Presentation"), SerializeField] private RectTransform threatRoot = null;
        [SerializeField] private RwrThreatIcon threatPrefab = null;

        internal RwrThreatIcon CreateThreat() => Instantiate(threatPrefab, threatRoot);
    }
}