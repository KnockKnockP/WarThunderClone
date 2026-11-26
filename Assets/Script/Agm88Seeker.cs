using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace WarThunderClone
{
    internal sealed class Agm88Seeker : MonoBehaviour
    {
        //s
        private const float SignalResponseTime = 0.05f;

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
        [Min(0f), SerializeField] private float contactMemoryTime = 5f;
        private readonly Dictionary<RadarTransmitter, Agm88Contact> _contacts = new();
        internal IReadOnlyCollection<Agm88Contact> Contacts => _contacts.Values;

        private double _lastSignalTime;
        private RadarTransmitter _launchTarget;
        internal Agm88Contact SelectedContact { get; private set; }
        internal bool HasSelectedSignal { get; private set; }
        internal Vector3 SelectedSignalDirection { get; private set; }
        //radians/s
        internal Vector3 SelectedSignalAngularVelocity { get; private set; }

        private void OnDisable()
        {
            _contacts.Clear();
            _launchTarget = null;
            ResetSelection();
        }

        internal bool TrySelectContact(Agm88Contact contact)
        {
            if (!isActiveAndEnabled ||
                missile.Launched ||
                contact == null ||
                contact.Transmitter == null ||
                !_contacts.TryGetValue(contact.Transmitter, out Agm88Contact current) ||
                current != contact)
                return false;

            if (SelectedContact == contact)
                return true;

            SelectedContact = contact;
            ResetSelectedSignal();
            UpdateSelectedSignal();
            return true;
        }

        internal void ClearSelection()
        {
            if (!missile.Launched)
                ResetSelection();
        }

        internal void CommitLaunch() => _launchTarget = SelectedContact?.Transmitter;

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

                Vector3 direction = transmitter.Position - transform.position;
                if (direction.sqrMagnitude == 0f)
                    continue;

                Vector2 angles = RadarMath.GetGimbalAngles(transform.InverseTransformDirection(direction));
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
                               direction.normalized,
                               power,
                               assessment);

                if (missile.Launched && transmitter == _launchTarget)
                    SelectedContact = contact;
            }

            ExpireContacts();
            UpdateSelectedSignal();
        }

        private void ExpireContacts()
        {
            using (ListPool<RadarTransmitter>.Get(out List<RadarTransmitter> expiredEmitters))
            {
                foreach (KeyValuePair<RadarTransmitter, Agm88Contact> entry in _contacts)
                    if (entry.Key == null || Time.fixedTimeAsDouble - entry.Value.LastReceptionTime > contactMemoryTime)
                        expiredEmitters.Add(entry.Key);

                foreach (RadarTransmitter transmitter in expiredEmitters)
                {
                    if (_contacts[transmitter] == SelectedContact)
                        ResetSelection();

                    _contacts.Remove(transmitter);
                }
            }
        }

        private void UpdateSelectedSignal()
        {
            if (SelectedContact is not { IsReceiving: true })
            {
                ResetSelectedSignal();
                return;
            }

            Vector3 measuredDirection = SelectedContact.WorldDirection;
            if (!HasSelectedSignal)
            {
                HasSelectedSignal = true;
                SelectedSignalDirection = measuredDirection;
                _lastSignalTime = SelectedContact.LastReceptionTime;
                return;
            }

            float elapsed = (float)(SelectedContact.LastReceptionTime - _lastSignalTime);
            if (elapsed <= 0f)
                return;

            Vector3 predictedDirection = SeekerTrackingMath.PredictDirection(SelectedSignalDirection,
                                                                             SelectedSignalAngularVelocity,
                                                                             elapsed);
            (SelectedSignalDirection, SelectedSignalAngularVelocity) = SeekerTrackingMath.FilterTrack(predictedDirection,
                                                                                                      measuredDirection,
                                                                                                      SelectedSignalAngularVelocity,
                                                                                                      SignalResponseTime,
                                                                                                      elapsed);
            _lastSignalTime = SelectedContact.LastReceptionTime;
        }

        private void ResetSelection()
        {
            SelectedContact = null;
            ResetSelectedSignal();
        }

        private void ResetSelectedSignal()
        {
            HasSelectedSignal = false;
            SelectedSignalDirection = SelectedSignalAngularVelocity = Vector3.zero;
            _lastSignalTime = 0d;
        }
    }
}