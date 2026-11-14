using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal sealed class CombatArea
    {
        [SerializeField] private BoxCollider bounds = null;
        internal BoxCollider Bounds => bounds;
        
        [Min(0), SerializeField] private int minDummyAaaCount = 0, maxDummyAaaCount = 0;
        internal int MinDummyAaaCount => minDummyAaaCount;
        internal int MaxDummyAaaCount => maxDummyAaaCount;
        
        [SerializeField] private TargetScript targetPrefab = null;
        internal TargetScript TargetPrefab => targetPrefab;
        
        [Range(0f, 1f), SerializeField] private float dummyAaaTargetBias = 0f;
        internal float DummyAaaTargetBias => dummyAaaTargetBias;
    }
}