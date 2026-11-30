using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace WarThunderClone
{
    internal static class BulletContacts
    {
        private static readonly HashSet<EntityId> Colliders = new();
        
        internal static void Register(EntityId collider)
        {
            lock (Colliders)
                Colliders.Add(collider);
        }
        
        internal static void Unregister(EntityId collider)
        {
            lock (Colliders)
                Colliders.Remove(collider);
        }

        //AI
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            lock (Colliders)
                Colliders.Clear();
            
            Physics.ContactModifyEvent -= ModifyContacts;
            Physics.ContactModifyEventCCD -= ModifyCcdContacts;
            Physics.ContactModifyEvent += ModifyContacts;
            Physics.ContactModifyEventCCD += ModifyCcdContacts;
        }

        private static void ModifyContacts(PhysicsScene scene, NativeArray<ModifiableContactPair> pairs) => SuppressImpulses(pairs, false);

        private static void ModifyCcdContacts(PhysicsScene scene, NativeArray<ModifiableContactPair> pairs) => SuppressImpulses(pairs, true);

        //AI
        private static void SuppressImpulses(NativeArray<ModifiableContactPair> pairs, bool ccd)
        {
            lock (Colliders)
                for (int i = 0; i < pairs.Length; ++i)
                {
                    ModifiableContactPair pair = pairs[i];
                    bool bulletFirst = Colliders.Contains(pair.colliderEntityId);
                    if (!bulletFirst && !Colliders.Contains(pair.otherColliderEntityId))
                        continue;

                    if (ccd)
                        for (int contact = 0; contact < pair.contactCount; ++contact)
                            pair.SetMaxImpulse(contact, 0f);
                    else
                    {
                        ModifiableMassProperties mass = pair.massProperties;
                        if (bulletFirst)
                            mass.otherInverseMassScale = mass.otherInverseInertiaScale = 0f;
                        else
                            mass.inverseMassScale = mass.inverseInertiaScale = 0f;
                        
                        pair.massProperties = mass;
                    }
                }
        }
    }
}