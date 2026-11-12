using UnityEngine;

namespace WarThunderClone
{
    internal struct PylonAttachment
    {
        internal WeaponScript Weapon { get; set; }
        internal Rigidbody Body { get; set; }
        internal Vector3 LocalPosition { get; set; }
        internal Quaternion LocalRotation { get; set; }
        internal RigidbodyInterpolation Interpolation { get; set; }
    }
}