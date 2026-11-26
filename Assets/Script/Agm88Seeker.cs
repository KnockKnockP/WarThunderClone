using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace WarThunderClone
{
    internal sealed class Agm88Seeker : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Agm88Script missile = null;
        [SerializeField] private RwrThreatLibrary threatLibrary = null;
        
        [Header("Coverage"), SerializeField] private Vector2 fov = new(120f, 120f);
        internal Vector2 Fov => fov;

        //Hz
        [Header("Reception"), SerializeField] private Vector2 frequencyRangeHz = new(500000000f, 20000000000f);
        //dBi
        [SerializeField] private float antennaGainDb = 0f;
        //W
        [Min(0f), SerializeField] private float minimumReceivedPower = 0.000000031260794f;
        //s
        [Min(0f), SerializeField] private float contactMemoryTime = 1f;
        private readonly Dictionary<RadarTransmitter, Agm88Contact> _contacts = new();
        internal IReadOnlyCollection<Agm88Contact> Contacts => _contacts.Values;

        private void OnDisable() => _contacts.Clear();

        internal void Simulate()
        {
            if (!isActiveAndEnabled)
                return;

            foreach (Agm88Contact contact in _contacts.Values)
                contact.ClearReception();

            foreach (RadarTransmitter transmitter in RadarTransmitter.ActiveSources)
            {
                if (!transmitter.IsEmitting)
                    continue;

                bool belongsToMissile = transmitter.transform.IsChildOf(missile.transform), belongsToOwner = missile.Owner != null && transmitter.transform.IsChildOf(missile.Owner);
                if (belongsToMissile || belongsToOwner)
                    continue;

                Vector3 direction = transform.InverseTransformDirection(transmitter.Position - transform.position);
                if (direction.sqrMagnitude == 0f)
                    continue;

                Vector2 angles = RadarMath.GetGimbalAngles(direction);
                if (Mathf.Abs(angles.x) > fov.x * 0.5f || Mathf.Abs(angles.y) > fov.y * 0.5f)
                    continue;

                RwrThreatAssessment assessment = threatLibrary != null ? threatLibrary.Assess(transmitter.Signature) : RwrThreatAssessment.Unknown;
                if (!assessment.Identified || !transmitter.TryGetReceivedPower(transform.position,
                                                                               frequencyRangeHz,
                                                                               antennaGainDb,
                                                                               minimumReceivedPower,
                                                                               out double power))
                    continue;

                if (!_contacts.TryGetValue(transmitter, out Agm88Contact contact))
                {
                    contact = new Agm88Contact(transmitter);
                    _contacts.Add(transmitter, contact);
                }

                contact.Update(angles,
                               power,
                               assessment);
            }

            ExpireContacts();
        }

        private void ExpireContacts()
        {
            using (ListPool<RadarTransmitter>.Get(out List<RadarTransmitter> expiredEmitters))
            {
                foreach (KeyValuePair<RadarTransmitter, Agm88Contact> entry in _contacts)
                    if (entry.Key == null || Time.fixedTimeAsDouble - entry.Value.LastReceptionTime > contactMemoryTime)
                        expiredEmitters.Add(entry.Key);

                foreach (RadarTransmitter transmitter in expiredEmitters)
                    _contacts.Remove(transmitter);
            }
        }
    }
}