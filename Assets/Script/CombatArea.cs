using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal sealed class CombatArea
    {
        [Min(0), SerializeField] private int minDummyAAACount, maxDummyAAACount;
        [SerializeField] private BoxCollider bounds;
        internal BoxCollider Bounds => bounds;
        [SerializeField] private TargetScript targetPrefab;
        internal TargetScript TargetPrefab => targetPrefab;
        internal int MinDummyAAACount => minDummyAAACount;
        internal int MaxDummyAAACount => maxDummyAAACount;
        [Range(0f, 1f), SerializeField] private float dummyAAATargetBias;
        internal float DummyAAATargetBias => dummyAAATargetBias;
    }
}