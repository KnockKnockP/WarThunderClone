using System.Collections.Generic;
using static System.Linq.Enumerable;
using UnityEngine;

namespace WarThunderClone
{
    internal abstract class RwrReceiver : MonoBehaviour
    {
        //W
        private const float DetectionThreshold = 0.000000001f;

        [Header("Coverage"), SerializeField] private RwrCoverage coverage = new(0f,
                                                                                360f,
                                                                                60f);

        //Hz
        [Header("Frequency"), SerializeField] private Vector2 frequencyRangeHz = new(500000000f, 20000000000f);

        [Header("Identification"), SerializeField] private RwrThreatLibrary threatLibrary = null;

        //W
        protected float MinimumReceivedPower => DetectionThreshold;
        //s
        [Header("Reception"), Min(0f), SerializeField] private float contactMemoryTime = 5f;
        private readonly Dictionary<RadarTransmitter, RwrContact> _contacts = new();
        private readonly List<RadarTransmitter> _expiredEmitters = new();
        internal IReadOnlyCollection<RwrContact> Contacts => _contacts.Values;
        internal virtual RwrContact PrimaryThreat
        {
            get
            {
                if (!isActiveAndEnabled)
                    return null;

                RwrContact primary = null;
                foreach (RwrContact contact in Contacts)
                    if (primary == null ||
                        contact.Assessment.State > primary.Assessment.State ||
                        (contact.Assessment.State == primary.Assessment.State && contact.ReceivedPower > primary.ReceivedPower))
                        primary = contact;

                return primary;
            }
        }

        private void FixedUpdate() => ExpireContacts();

        private void OnDisable()
        {
            _contacts.Clear();
            _expiredEmitters.Clear();
        }

        internal virtual float GetReportedBearing(float bearing) => bearing;

        protected virtual bool CanReceive(Vector3 localDirection) => true;

        internal void ReceiveEmission(RadarTransmitter transmitter)
        {
            if (!TryGetDirection(transmitter.Position,
                                 out float bearing,
                                 out float elevation))
                return;

            const float antennaGainDb = 0f;
            if (!transmitter.TryGetReceivedPower(transform.position,
                                                 frequencyRangeHz,
                                                 antennaGainDb,
                                                 DetectionThreshold,
                                                 out double power))
                return;

            if (!_contacts.TryGetValue(transmitter, out RwrContact contact))
            {
                contact = new RwrContact();
                _contacts.Add(transmitter, contact);
            }

            RadarSignature signature = transmitter.Signature;
            RwrThreatAssessment assessment = threatLibrary != null ? threatLibrary.Assess(signature) : RwrThreatAssessment.Unknown;
            contact.Update(new Vector2(bearing, elevation),
                           power,
                           assessment);
        }

        private bool TryGetDirection(Vector3 emitterPosition,
                                      out float bearing,
                                      out float elevation)
        {
            bearing = 0f;
            elevation = 0f;
            if (!isActiveAndEnabled)
                return false;

            Vector3 direction = transform.InverseTransformDirection(emitterPosition - transform.position);
            if (direction.sqrMagnitude == 0f || !CanReceive(direction))
                return false;

            Vector2 angles = RadarMath.GetGimbalAngles(direction);
            bearing = Mathf.Repeat(angles.x, 360f);
            elevation = angles.y;
            return coverage.Contains(bearing, elevation);
        }

        private void ExpireContacts()
        {
            _expiredEmitters.Clear();
            foreach (KeyValuePair<RadarTransmitter, RwrContact> entry in _contacts.Where(entry => Time.fixedTimeAsDouble - entry.Value.LastReceptionTime > contactMemoryTime))
                _expiredEmitters.Add(entry.Key);

            foreach (RadarTransmitter emitter in _expiredEmitters)
                _contacts.Remove(emitter);
        }
    }
}