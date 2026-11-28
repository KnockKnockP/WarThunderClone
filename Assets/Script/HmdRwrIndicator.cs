using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class HmdRwrIndicator : MonoBehaviour
    {
        [Header("Symbols"), SerializeField] private TMP_Text threatText = null;
        [SerializeField] private RectTransform threatDiamond = null, ring = null;

        internal void SetData(RwrReceiver receiver, Vector3 viewDirection)
        {
            RwrContact threat = receiver != null && receiver.isActiveAndEnabled ? receiver.PrimaryThreat : null;
            gameObject.SetActive(threat != null);
            if (threat == null)
                return;

            Vector3 localView = receiver.transform.InverseTransformDirection(viewDirection);
            float azimuth = RadarMath.GetGimbalAngles(localView).x;
            ring.localRotation = Quaternion.Euler(0f,
                                                  0f,
                                                  -azimuth);

            threatText.text = threat.Assessment.Code;
            threatDiamond.gameObject.SetActive(true);

            float angle = receiver.GetReportedBearing(threat.Direction.x) * Mathf.Deg2Rad, radius = ring.rect.width * 0.5f + threatDiamond.rect.width * 0.5f + 3f;
            threatDiamond.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
        }
    }
}