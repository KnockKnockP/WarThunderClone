using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    [CreateAssetMenu(fileName = "LoadoutCatalog", menuName = "WarThunderClone/Loadout Catalog")]
    internal sealed class LoadoutCatalog : ScriptableObject
    {
        [SerializeField] private AircraftLoadoutDefinition[] defaultLoadouts = null;
        [SerializeField] private WeaponScript[] weaponPrefabs = null;

        internal IReadOnlyList<AircraftLoadoutDefinition> DefaultLoadouts => defaultLoadouts;
        internal IReadOnlyList<WeaponScript> WeaponPrefabs => weaponPrefabs;
    }
}