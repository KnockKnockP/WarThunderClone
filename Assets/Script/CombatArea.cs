using System;
using System.Collections.Generic;
using static System.Linq.Enumerable;
using UnityEngine;
using UnityEngine.Serialization;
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
        
        [Header("Ground"), Min(0), SerializeField, FormerlySerializedAs("minZsu232Count")] private int minZu232Count = 0;
        [Min(0), SerializeField, FormerlySerializedAs("maxZsu232Count")] private int maxZu232Count = 0;
        internal int MinZu232Count => minZu232Count;
        internal int MaxZu232Count => maxZu232Count;
        
        [SerializeField] private TargetScript targetPrefab = null;
        internal TargetScript TargetPrefab => targetPrefab;
        
        [Range(0f, 1f), SerializeField, FormerlySerializedAs("zsu232TargetBias")] private float zu232TargetBias = 0f;
        internal float Zu232TargetBias => zu232TargetBias;

        [Header("SA-6"), Min(0), SerializeField] private int sa6Count = 0;
        internal int Sa6Count => sa6Count;
        [Range(0f, 1f), SerializeField] private float sa6TargetBias = 0f;
        internal float Sa6TargetBias => sa6TargetBias;

        internal bool AllowsAircraft(AircraftType aircraft) => (aircraftTypes & (AircraftTypeMask)(1 << (int)aircraft)) != 0;

        internal AircraftLoadoutDefinition GetAiLoadout(AircraftType aircraft) => (from entry 
                                                                                   in AILoadouts 
                                                                                   let loadout = entry.Loadout
                                                                                   where entry.Aircraft == aircraft && loadout.Aircraft == aircraft
                                                                                   select loadout).FirstOrDefault();

        internal float GetRandomPatrolLegLength() => Random.Range(minPatrolLegLength, maxPatrolLegLength);
    }
}