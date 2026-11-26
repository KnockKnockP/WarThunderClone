using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Sa6Launcher : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;
        [SerializeField] private Pylon pylon = null;
        internal Pylon Pylon => pylon;
        internal Sa6Radar Radar { get; set; }
        internal int Ammo => pylon.GetAmmo(WeaponType.ThreeM9M);

        [Header("Launcher"), SerializeField] private Transform azimuthPivot = null;
        internal Transform AzimuthPivot => azimuthPivot;

        private void Awake() => pylon.Initialize(rigidbody, transform);
    }
}