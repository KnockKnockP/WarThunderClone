using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Sa6Launcher : MonoBehaviour
    {
        //degrees/s
        private const float AzimuthSpeed = 15f,
        //degrees
                            AlignmentTolerance = 1f;

        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;
        [SerializeField] private Pylon pylon = null;
        internal Sa6Radar Radar { get; set; }

        [Header("Launcher"), SerializeField] private Transform azimuthPivot = null;

        private void Awake() => pylon.Initialize(rigidbody, transform);

        private void FixedUpdate()
        {
            RadarReturn? trackedReturn = Radar != null ? Radar.TrackedReturn : null;
            if (!trackedReturn.HasValue)
                return;

            Vector3 direction = azimuthPivot.parent.InverseTransformDirection(trackedReturn.Value.Position - azimuthPivot.position);
            float azimuth = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            azimuthPivot.localRotation = Quaternion.RotateTowards(azimuthPivot.localRotation,
                                                                  Quaternion.Euler(0f,
                                                                                   azimuth,
                                                                                   0f),
                                                                  AzimuthSpeed * Time.fixedDeltaTime);
        }

        internal bool TryFire()
        {
            if (!isActiveAndEnabled ||
                Radar == null ||
                !((IRadarFireControl)Radar).TryGetLaunchReturn(out RadarReturn radarReturn))
                return false;

            if (pylon.GetNextWeapon(WeaponType._3M9M) is not SemiActiveRadarMissile missile)
                return false;

            pylon.SynchronizeAttachedBodies();
            Vector3 direction = radarReturn.Position - missile.transform.position, horizontalDirection = Vector3.ProjectOnPlane(direction, azimuthPivot.parent.up);
            if (!Sa6Radar.IsWithinShootRange(direction.magnitude) ||
                horizontalDirection.sqrMagnitude == 0f ||
                Vector3.Angle(azimuthPivot.forward, horizontalDirection) > AlignmentTolerance)
                return false;

            return missile.TryPrepareLaunch(Radar) &&
                   pylon.TryRelease(missile);
        }
    }
}