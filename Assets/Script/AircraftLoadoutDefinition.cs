using UnityEngine;

namespace WarThunderClone
{
    internal abstract class AircraftLoadoutDefinition : ScriptableObject
    {
        internal abstract AircraftType Aircraft { get; }
        
        protected static void ClearWeapon(ref WeaponType station, WeaponType weapon)
        {
            if (station == weapon)
                station = WeaponType.None;
        }

        internal abstract void BuildUI(HangarScript hangarScript);
    }
}