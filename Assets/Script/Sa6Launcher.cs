using UnityEngine;

namespace WarThunderClone
{
    internal sealed class Sa6Launcher : MonoBehaviour
    {
        //degrees/s
        private const float AzimuthSpeed = 15f,
        //degrees
                            AlignmentTolerance = 1f,
        //m
                            LaunchClearanceDistance = 100f,
                            LaunchClearanceRadius = 0.165f;

        [Header("Dependencies"), SerializeField] private Rigidbody rigidbody = null;
        [SerializeField] private Pylon pylon = null;
        internal Pylon Pylon => pylon;
        internal Sa6Radar Radar { get; set; }
        internal int Ammo => pylon.GetAmmo(WeaponType.ThreeM9M);

        [Header("Launcher"), SerializeField] private Transform azimuthPivot = null;
        internal Transform AzimuthPivot => azimuthPivot;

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

            if (pylon.GetNextWeapon(WeaponType.ThreeM9M) is not SemiActiveRadarMissile missile)
                return false;

            pylon.SynchronizeAttachedBodies();
            Vector3 position = missile.transform.position,
                    direction = radarReturn.Position - position,
                    horizontalDirection = Vector3.ProjectOnPlane(direction, azimuthPivot.parent.up);
            if (!Sa6Radar.IsWithinShootRange(direction.magnitude) ||
                horizontalDirection.sqrMagnitude == 0f ||
                Vector3.Angle(azimuthPivot.forward, horizontalDirection) > AlignmentTolerance)
                return false;

            int worldMask = LayerMask.GetMask("World");
            bool blocked = Physics.Linecast(position,
                                            radarReturn.Position,
                                            worldMask,
                                            QueryTriggerInteraction.Ignore) || Physics.SphereCast(position,
                                                                                                  LaunchClearanceRadius,
                                                                                                  missile.transform.forward,
                                                                                                  out _,
                                                                                                  LaunchClearanceDistance,
                                                                                                  worldMask,
                                                                                                  QueryTriggerInteraction.Ignore);
            return !blocked &&
                   missile.TryPrepareLaunch(Radar) &&
                   pylon.TryRelease(missile);
        }
    }
}