using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class WesternRwrDisplay : MonoBehaviour
    {
        [Header("Presentation"), SerializeField] private RectTransform threatRoot = null;
        [SerializeField] private RwrThreatIcon threatPrefab = null;
        private WesternRwr _receiver;
        private WesternRwrSymbology _symbology;
        private readonly Dictionary<RwrContact, RwrThreatIcon> _threats = new();
        private readonly HashSet<RwrContact> _expiredContacts = new();

        private void LateUpdate() => UpdateThreats();

        private void OnDisable() => ClearThreats();

        internal void Initialize(WesternRwr receiver, WesternRwrSymbology symbology)
        {
            ClearThreats();
            
            _receiver = receiver;
            _symbology = symbology;
            UpdateThreats();
        }

        private void UpdateThreats()
        {
            if (_receiver == null || !_receiver.isActiveAndEnabled)
            {
                ClearThreats();
                return;
            }

            _expiredContacts.UnionWith(_threats.Keys);
            foreach (RwrContact contact in _receiver.Contacts)
            {
                if (!_threats.TryGetValue(contact, out RwrThreatIcon threat))
                {
                    threat = CreateThreat();
                    _threats.Add(contact, threat);
                }

                RwrThreatAssessment assessment = contact.Assessment;
                threat.SetThreat(assessment.Code,
                                 assessment.Domain,
                                 assessment.State);
                const float threatRadius = 0.75f;
                threat.SetBearing(contact.Direction.x, threatRadius);
                _expiredContacts.Remove(contact);
            }

            foreach (RwrContact contact in _expiredContacts)
            {
                RwrThreatIcon threat = _threats[contact];
                threat.gameObject.SetActive(false);
                Destroy(threat.gameObject);
                _threats.Remove(contact);
            }
            _expiredContacts.Clear();
        }

        private void ClearThreats()
        {
            foreach (RwrThreatIcon threat in _threats.Values)
            {
                threat.gameObject.SetActive(false);
                Destroy(threat.gameObject);
            }
            
            _threats.Clear();
            _expiredContacts.Clear();
        }

        private RwrThreatIcon CreateThreat()
        {
            RwrThreatIcon threat = Instantiate(threatPrefab, threatRoot);
            threat.SetSymbology(_symbology);
            return threat;
        }
    }
}