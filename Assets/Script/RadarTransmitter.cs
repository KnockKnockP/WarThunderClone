using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RadarTransmitter : MonoBehaviour
    {
        private static readonly HashSet<RadarTransmitter> Sources = new();
        internal static IReadOnlyCollection<RadarTransmitter> ActiveSources => Sources;

        [Header("Identification"), SerializeField] private RadarFamily family = RadarFamily.AN_AWG_9;
        internal RadarFamily Family => family;

        //degrees
        [Header("Antenna"), Range(0.01f, 179f), SerializeField] private float fov = 2.3f;
        //dBi
        [SerializeField] private float antennaGainDb = 37.4f;
        //W
        [Header("Transmitter"), Min(0f), SerializeField] private float transmitPower = 10000f;
        //m
        [Min(0.0001f), SerializeField] private float wavelength = 0.03f;
        //Hz
        internal double Frequency
        {
            get
            {
                const double speedOfLight = 299792458d;
                return speedOfLight / wavelength;
            }
        }
        internal RadarBand Band => RadarMath.GetFrequencyBand(Frequency);
        internal RadarEmissionState State { get; set; }
        internal bool IsEmitting => isActiveAndEnabled && State != RadarEmissionState.Off;
        internal bool IsIlluminating => IsEmitting && State == RadarEmissionState.Illuminate;
        internal Vector3 Position => transform.position;
        internal float TransmitPower => transmitPower;
        internal float Wavelength => wavelength;

        [Header("Collision"), SerializeField] private LayerMask blockingMask = 0;

        private void OnEnable() => Sources.Add(this);

        private void OnDisable() => Sources.Remove(this);

        internal void SimulateIllumination(Transform owner, HashSet<RadarReflectionSource> missileTargets = null)
        {
            if (!IsEmitting)
                return;

            foreach (RadarReflectionSource source in RadarReflectionSource.ActiveSources)
            {
                RwrReceiver rwr = source.Rwr;
                if (rwr == null || source.transform.IsChildOf(owner))
                    continue;

                rwr.ReceiveEmission(this,
                                    IsIlluminating &&
                                    missileTargets != null &&
                                    missileTargets.Contains(source));
            }
        }

        internal bool TryGetReceivedPower(Vector3 receiverPosition,
                                          Vector2 frequencyRangeGHz,
                                          float receiveGainDb,
                                          float minimumReceivedPowerDbm,
                                          out double receivedPower)
        {
            receivedPower = 0d;
            
            double frequencyGHz = Frequency / 1_000_000_000d;
            if (frequencyGHz < frequencyRangeGHz.x ||
                frequencyGHz > frequencyRangeGHz.y ||
                !TryIlluminate(receiverPosition, out double transmitGain))
                return false;

            receivedPower = RadarMath.GetDirectReceivedPower(transmitPower,
                                                             transmitGain,
                                                             UnitConvertor.FromDecibels(receiveGainDb),
                                                             wavelength,
                                                             Vector3.Distance(Position, receiverPosition));
            return UnitConvertor.ToDecibels(receivedPower) + 30d >= minimumReceivedPowerDbm;
        }

        internal bool TryIlluminate(Vector3 position, out double transmitGain)
        {
            transmitGain = GetAntennaGain(position);
            bool hasIlluminationPower = IsEmitting && transmitGain > 0d;
            if (!hasIlluminationPower)
                return false;

            bool isOccluded = Physics.Linecast(Position,
                                               position,
                                               blockingMask,
                                               QueryTriggerInteraction.Ignore);
            return !isOccluded;
        }

        private double GetAntennaGain(Vector3 position)
        {
            Vector3 toPosition = position - Position;
            if (toPosition.sqrMagnitude == 0f)
                return 0d;

            float angle = Vector3.Angle(transform.forward, toPosition);
            return angle <= fov * 0.5f ? UnitConvertor.FromDecibels(antennaGainDb) * RadarMath.GetBeamGain(angle, fov) : 0d;
        }
    }
}