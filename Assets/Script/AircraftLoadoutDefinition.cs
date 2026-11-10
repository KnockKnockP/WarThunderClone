using UnityEngine;

namespace WarThunderClone
{
    internal abstract class AircraftLoadoutDefinition : ScriptableObject
    {
        internal abstract AircraftType Aircraft { get; }

        internal abstract void Validate();

        internal abstract void BuildUI(HangarScript hangarScript);
    }
}