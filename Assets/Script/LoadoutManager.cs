using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WarThunderClone
{
    internal static class LoadoutManager
    {
        private static readonly Dictionary<AircraftType, AircraftLoadoutDefinition> Loadouts = new();
        private static readonly Dictionary<WeaponType, WeaponScript> WeaponPrefabs = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Application.quitting -= Reset;
            
            foreach (AircraftLoadoutDefinition loadout in Loadouts.Values)
                Object.Destroy(loadout);
            
            Loadouts.Clear();
            WeaponPrefabs.Clear();
        }

        //AI
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            LoadoutCatalog catalog = Resources.Load<LoadoutCatalog>("LoadoutCatalog");
            foreach (AircraftLoadoutDefinition definition in catalog.DefaultLoadouts)
            {
                AircraftLoadoutDefinition loadout = Object.Instantiate(definition);
                loadout.hideFlags = HideFlags.DontSave;
                Loadouts.Add(loadout.Aircraft, loadout);
            }
            
            foreach (WeaponScript prefab in catalog.WeaponPrefabs)
                WeaponPrefabs.Add(prefab.Weapon, prefab);
            
            Application.quitting += Reset;
        }

        internal static AircraftLoadoutDefinition GetLoadout(AircraftType aircraft)
        {
            Loadouts.TryGetValue(aircraft, out AircraftLoadoutDefinition loadout);
            return loadout;
        }

        internal static WeaponScript GetWeaponPrefab(WeaponType weaponType) => weaponType == WeaponType.None ? null : WeaponPrefabs[weaponType];
    }
}