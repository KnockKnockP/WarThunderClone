using UnityEngine;

namespace WarThunderClone
{
    internal sealed class CameraOrbit
    {
        //degrees
        internal const float MaximumPitch = 89f;

        private Vector3 _referenceOffset;
        private Quaternion _referenceRotation;
        private float _yaw, _pitch;
        internal Vector3 Offset { get; private set; }
        internal Quaternion Rotation { get; private set; }

        internal void Initialize(Vector3 localOffset, Quaternion rotation)
        {
            _referenceOffset = rotation * localOffset;
            _referenceRotation = rotation;
            _yaw = _pitch = 0f;
            Offset = _referenceOffset;
            Rotation = _referenceRotation;
        }

        //AI
        internal void Rotate(Vector2 deltaDegrees)
        {
            _yaw += deltaDegrees.x;
            _pitch = Mathf.Clamp(_pitch - deltaDegrees.y,
                                 -MaximumPitch,
                                 MaximumPitch);

            Quaternion yaw = Quaternion.AngleAxis(_yaw, Vector3.up),
                       pitch = Quaternion.AngleAxis(_pitch, yaw * (_referenceRotation * Vector3.right)),
                       orbit = pitch * yaw;
            Offset = orbit * _referenceOffset;
            Rotation = orbit * _referenceRotation;
        }
    }
}