using UnityEngine;

namespace WarThunderClone
{
    internal static class ProjectileCollisions
    {
        internal static void IgnoreOwner(Transform projectile, Transform owner) => IgnoreOwner(projectile, owner.GetComponentsInChildren<Collider>(true));

        internal static void IgnoreOwner(Transform projectile, Collider[] ownerColliders)
        {
            Collider[] projectileColliders = projectile.GetComponentsInChildren<Collider>(true);
            foreach (Collider ownerCollider in ownerColliders)
            {
                if (ownerCollider.transform.IsChildOf(projectile))
                    continue;

                foreach (Collider projectileCollider in projectileColliders)
                    Physics.IgnoreCollision(projectileCollider, ownerCollider);
            }
        }
    }
}