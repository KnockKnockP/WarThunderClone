using UnityEngine;

namespace WarThunderClone
{
    internal sealed class RadarTransmitter : MonoBehaviour
    {
        //degrees
        [Header("Antenna"), Range(0.01f, 179f), SerializeField] private float fov = 2.3f;
        //dBi
        [SerializeField] private float antennaGainDb = 37.4f;
        //W
        [Header("Transmitter"), Min(0f), SerializeField] private float transmitPower = 10000f;
        //m
        [Min(0.0001f), SerializeField] private float wavelength = 0.03f;
        internal bool Transmitting { get; set; }
        internal bool Illuminating { get; set; }
        internal Vector3 Position => transform.position;
        internal float TransmitPower => transmitPower;
        internal float Wavelength => wavelength;

        internal double GetAntennaGain(Vector3 position)
        {
            if (!isActiveAndEnabled || !Transmitting)
                return 0d;

            Vector3 toPosition = position - Position;
            if (toPosition.sqrMagnitude == 0f)
                return 0d;

            float angle = Vector3.Angle(transform.forward, toPosition);
            return angle <= fov * 0.5f ? UnitConvertor.FromDecibels(antennaGainDb) * RadarMath.GetBeamGain(angle, fov) : 0d;
        }
    }
}