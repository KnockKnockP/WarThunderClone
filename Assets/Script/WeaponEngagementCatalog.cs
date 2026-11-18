using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    [CreateAssetMenu(fileName = "WeaponEngagementCatalog", menuName = "WarThunderClone/AI/Weapon Engagement Catalog")]
    internal sealed class WeaponEngagementCatalog : ScriptableObject
    {
        [SerializeField] private WeaponEngagementRanges[] weapons = Array.Empty<WeaponEngagementRanges>();
        internal IReadOnlyList<WeaponEngagementRanges> Weapons => weapons;
    }
}