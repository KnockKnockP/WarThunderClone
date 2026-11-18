using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal sealed class WeaponEngagementRanges
    {
        [SerializeField] private WeaponType weapon = WeaponType.None;
        internal WeaponType Weapon => weapon;

        [Min(0f), SerializeField] private float engagementRangeNmi = 0f;
        internal float EngagementRangeNmi => engagementRangeNmi;

        [Min(0f), SerializeField] private float employmentRangeNmi = 0f;
        internal float EmploymentRangeNmi => employmentRangeNmi;

        //s
        [Min(0f), SerializeField] private float postLaunchCooldownSeconds = 20f;
        internal float PostLaunchCooldownSeconds => postLaunchCooldownSeconds;

        [SerializeField] private bool overrideRanges = false;
        internal bool OverrideRanges => overrideRanges;
    }
}