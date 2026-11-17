using System;

namespace WarThunderClone
{
    [Flags]
    internal enum AircraftTypeMask
    {
        None = 0,
        F_14 = 1 << (int)AircraftType.F_14,
        MiG_29 = 1 << (int)AircraftType.MiG_29,
        F_16 = 1 << (int)AircraftType.F_16,
        F_15 = 1 << (int)AircraftType.F_15,
        All = F_14 | MiG_29 | F_16 | F_15
    }
}