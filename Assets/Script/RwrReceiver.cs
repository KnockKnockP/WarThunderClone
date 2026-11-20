using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal abstract class RwrReceiver : MonoBehaviour
    {
        [Header("Coverage"), SerializeField] private RwrCoverage coverage = new(0f,
                                                                                360f,
                                                                                60f);

        //GHz
        [Header("Frequency"), SerializeField] private Vector2 frequencyRangeGHz = new(0.5f, 20f);

        [Header("Identification"), SerializeField] private RwrThreatLibrary threatLibrary = null;

        //dBi
        [Header("Reception"), SerializeField] private float antennaGainDb = 0f;
        //dBm
        [SerializeField] private float minimumReceivedPowerDbm = -60f;
        protected float MinimumReceivedPowerDbm => minimumReceivedPowerDbm;
        //s
        [Min(0f), SerializeField] private float contactMemoryTime = 5f;
        private readonly Dictionary<RadarTransmitter, RwrContact> _contacts = new();
        private readonly List<RadarTransmitter> _expiredEmitters = new();
        internal IReadOnlyCollection<RwrContact> Contacts => _contacts.Values;

        private void FixedUpdate() => ExpireContacts();

        private void OnDisable()
        {
            _contacts.Clear();
            _expiredEmitters.Clear();
        }

        internal virtual float GetReportedBearing(float bearing) => bearing;

        internal void ReceiveEmission(RadarTransmitter transmitter,
                                      double transmitGain,
                                      bool supportsMissile = false)
        {
            if (!TryGetDirection(transmitter.Position,
                                 out float bearing,
                                 out float elevation))
                return;

            double frequencyGHz = transmitter.Frequency / 1_000_000_000d;
            if (frequencyGHz < frequencyRangeGHz.x || frequencyGHz > frequencyRangeGHz.y)
                return;

            double power = RadarMath.GetDirectReceivedPower(transmitter.TransmitPower,
                                                            transmitGain,
                                                            UnitConvertor.FromDecibels(antennaGainDb),
                                                            transmitter.Wavelength,
                                                            Vector3.Distance(transmitter.Position, transform.position));
            if (UnitConvertor.ToDecibels(power) + 30d < minimumReceivedPowerDbm)
                return;

            if (!_contacts.TryGetValue(transmitter, out RwrContact contact))
            {
                contact = new RwrContact(transmitter);
                _contacts.Add(transmitter, contact);
            }

            RadarEmissionState emissionState = supportsMissile ? RadarEmissionState.MissileIllumination : transmitter.State;
            RwrThreatAssessment assessment = threatLibrary != null ? threatLibrary.Assess(transmitter.Family, emissionState) : RwrThreatAssessment.Unknown;
            contact.Update(new Vector2(bearing, elevation),
                           power,
                           emissionState,
                           assessment);
        }

        internal bool TryGetDirection(Vector3 emitterPosition,
                                      out float bearing,
                                      out float elevation)
        {
            bearing = 0f;
            elevation = 0f;
            if (!isActiveAndEnabled)
                return false;

            Vector3 direction = transform.InverseTransformDirection(emitterPosition - transform.position);
            if (direction.sqrMagnitude == 0f)
                return false;

            Vector2 angles = RadarMath.GetGimbalAngles(direction);
            bearing = Mathf.Repeat(angles.x, 360f);
            elevation = angles.y;
            return coverage.Contains(bearing, elevation);
        }

        private void ExpireContacts()
        {
            _expiredEmitters.Clear();
            foreach (KeyValuePair<RadarTransmitter, RwrContact> entry in _contacts)
                if (Time.fixedTimeAsDouble - entry.Value.LastReceptionTime > contactMemoryTime)
                    _expiredEmitters.Add(entry.Key);

            foreach (RadarTransmitter emitter in _expiredEmitters)
                _contacts.Remove(emitter);
        }
    }
}