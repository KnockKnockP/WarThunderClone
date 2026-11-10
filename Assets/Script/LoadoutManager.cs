using System.Collections.Generic;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class LoadoutManager : Singleton<LoadoutManager>
    {
        [SerializeField] private AircraftLoadoutDefinition[] defaultLoadouts;
        [SerializeField] private WeaponScript[] weaponPrefabs;

        private readonly Dictionary<AircraftType, AircraftLoadoutDefinition> _loadouts = new();

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this)
                return;

            DontDestroyOnLoad(gameObject);

            foreach (AircraftLoadoutDefinition definition in defaultLoadouts)
                if (definition != null)
                    _loadouts.Add(definition.Aircraft, Instantiate(definition));
        }

        internal AircraftLoadoutDefinition GetLoadout(AircraftType aircraft)
        {
            _loadouts.TryGetValue(aircraft, out AircraftLoadoutDefinition loadout);
            return loadout;
        }

        internal WeaponScript GetWeaponPrefab(WeaponType weaponType)
        {
            foreach (WeaponScript prefab in weaponPrefabs)
                if (prefab.Weapon == weaponType)
                    return prefab;

            return null;
        }

        protected override void OnDestroy()
        {
            return;
            
            foreach (AircraftLoadoutDefinition loadout in _loadouts.Values)
                Destroy(loadout);

            base.OnDestroy();
        }
    }
}