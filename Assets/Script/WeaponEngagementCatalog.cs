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

        internal void GetAvailableRanges(AircraftScript aircraft, List<WeaponEngagementRanges> ranges)
        {
            ranges.Clear();
            
            foreach (WeaponEngagementRanges entry in Weapons)
            {
                bool hasEngagementRange = entry.EngagementRangeNmi > 0f || entry.OverrideRanges, canEmployWeapon = hasEngagementRange && entry.EmploymentRangeNmi > 0f;
                if (canEmployWeapon && aircraft.GetAmmo(entry.Weapon) > 0)
                    ranges.Add(entry);
            }
        }
    }
}