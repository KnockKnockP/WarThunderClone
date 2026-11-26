using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WarThunderClone
{
    [CreateAssetMenu(fileName = "CombatArea", menuName = "WarThunderClone/Combat Area")]
    internal sealed class CombatArea : ScriptableObject
    {
        [Header("Area"), SerializeField] private Bounds bounds = new(new Vector3(0f,
                                                                                 5000f,
                                                                                 0f),
                                                                 new Vector3(50000f,
                                                                             10000f,
                                                                             50000f));
        internal Bounds Bounds => bounds;

        [Header("Aircraft"), Min(0), SerializeField] private int minAircraftCount = 0, maxAircraftCount = 0;
        internal int MinAircraftCount => minAircraftCount;
        internal int MaxAircraftCount => maxAircraftCount;
        [SerializeField] private AircraftTypeMask aircraftTypes = AircraftTypeMask.F_14 | AircraftTypeMask.MiG_29;
        [SerializeField] private AircraftToLoadout[] aiLoadouts = Array.Empty<AircraftToLoadout>();
        private IReadOnlyList<AircraftToLoadout> AILoadouts => aiLoadouts;

        //m
        [Header("Patrol"), Min(1f), SerializeField] private float minPatrolLegLength = 7408f, maxPatrolLegLength = 14816f;
        
        [Header("Ground"), Min(0), SerializeField] private int minDummyAaaCount = 0, maxDummyAaaCount = 0;
        internal int MinDummyAaaCount => minDummyAaaCount;
        internal int MaxDummyAaaCount => maxDummyAaaCount;
        
        [SerializeField] private TargetScript targetPrefab = null;
        internal TargetScript TargetPrefab => targetPrefab;
        
        [Range(0f, 1f), SerializeField] private float dummyAaaTargetBias = 0f;
        internal float DummyAaaTargetBias => dummyAaaTargetBias;

        [Header("SA-6"), Min(0), SerializeField] private int sa6Count = 0;
        internal int Sa6Count => sa6Count;
        [Range(0f, 1f), SerializeField] private float sa6TargetBias = 0f;
        internal float Sa6TargetBias => sa6TargetBias;

        internal bool AllowsAircraft(AircraftType aircraft) => (aircraftTypes & (AircraftTypeMask)(1 << (int)aircraft)) != 0;

        internal AircraftLoadoutDefinition GetAiLoadout(AircraftType aircraft)
        {
            foreach (AircraftToLoadout entry in AILoadouts)
            {
                AircraftLoadoutDefinition loadout = entry.Loadout;
                if (entry.Aircraft == aircraft && loadout.Aircraft == aircraft)
                    return loadout;
            }

            return null;
        }

        internal float GetRandomPatrolLegLength() => Random.Range(minPatrolLegLength, maxPatrolLegLength);
    }
}