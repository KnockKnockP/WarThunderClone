using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RadarTransmitter : MonoBehaviour
    {
        private static readonly HashSet<RadarTransmitter> Sources = new();
        internal static IReadOnlyCollection<RadarTransmitter> ActiveSources => Sources;

        [Header("Identification"), SerializeField] private RadarFamily family = RadarFamily.AN_AWG_9;

        //degrees
        [Header("Antenna"), Range(0.01f, 179f), SerializeField] private float fov = 2.3f;
        //dBi
        [SerializeField] private float antennaGainDb = 37.4f;
        //W
        [Header("Transmitter"), Min(0f), SerializeField] private float transmitPower = 10000f;
        //m
        [Min(0.0001f), SerializeField] private float wavelength = 0.03f;
        [Header("Passive"), SerializeField] private bool modelSideLobes = false;
        //dB
        [Min(0f), SerializeField] private float sideLobeAttenuationDb = 30f, backLobeAttenuationDb = 50f;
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
        internal bool ContinuousWave { private get; set; }
        internal RadarSignature Signature => new(family,
                                                 Frequency,
                                                 State,
                                                 ContinuousWave && IsIlluminating);
        internal RadarEmissionState State { get; set; }
        internal bool IsEmitting => isActiveAndEnabled && State != RadarEmissionState.Off;
        internal bool IsIlluminating => IsEmitting && State == RadarEmissionState.Illuminate;
        internal Vector3 Position => transform.position;
        internal float TransmitPower => transmitPower;
        internal float Wavelength => wavelength;

        [Header("Collision"), SerializeField] private LayerMask blockingMask = 0;

        private void OnEnable() => Sources.Add(this);

        private void OnDisable() => Sources.Remove(this);

        internal void SimulateIllumination(Transform owner)
        {
            if (!IsEmitting)
                return;

            foreach (RadarReflectionSource source in RadarReflectionSource.ActiveSources)
            {
                RwrReceiver rwr = source.Rwr;
                if (rwr == null || source.transform.IsChildOf(owner))
                    continue;

                rwr.ReceiveEmission(this);
            }
        }

        //AI
        internal bool TryGetReceivedPower(Vector3 receiverPosition,
                                          Vector2 frequencyRangeHz,
                                          float receiveGainDb,
                                          float minimumReceivedPower,
                                          out double receivedPower)
        {
            receivedPower = 0d;
            
            double frequency = Frequency;
            if (frequency < frequencyRangeHz.x ||
                frequency > frequencyRangeHz.y ||
                !TryGetTransmitGain(receiverPosition,
                                    true,
                                    out double transmitGain))
                return false;

            receivedPower = RadarMath.GetDirectReceivedPower(transmitPower,
                                                             transmitGain,
                                                             UnitConvertor.FromDecibels(receiveGainDb),
                                                             wavelength,
                                                             Vector3.Distance(Position, receiverPosition));
            return receivedPower >= minimumReceivedPower;
        }

        internal bool TryIlluminate(Vector3 position, out double transmitGain) => TryGetTransmitGain(position,
                                                                                                     false,
                                                                                                     out transmitGain);

        //AI
        private bool TryGetTransmitGain(Vector3 position,
                                        bool includeSideLobes,
                                        out double transmitGain)
        {
            transmitGain = GetAntennaGain(position, includeSideLobes);
            bool hasIlluminationPower = IsEmitting && transmitGain > 0d;
            if (!hasIlluminationPower)
                return false;

            bool isOccluded = Physics.Linecast(Position,
                                               position,
                                               blockingMask,
                                               QueryTriggerInteraction.Ignore);
            return !isOccluded;
        }

        //AI
        private double GetAntennaGain(Vector3 position, bool includeSideLobes)
        {
            Vector3 toPosition = position - Position;
            if (toPosition.sqrMagnitude == 0f)
                return 0d;

            float angle = Vector3.Angle(transform.forward, toPosition);
            double beamGain = RadarMath.GetBeamGain(angle, fov);
            if (angle > fov * 0.5f)
            {
                if (!includeSideLobes || !modelSideLobes)
                    return 0d;

                float attenuationDb = angle <= 90f ? sideLobeAttenuationDb : backLobeAttenuationDb;
                beamGain = System.Math.Max(beamGain, UnitConvertor.FromDecibels(-attenuationDb));
            }

            return UnitConvertor.FromDecibels(antennaGainDb) * beamGain;
        }
    }
}