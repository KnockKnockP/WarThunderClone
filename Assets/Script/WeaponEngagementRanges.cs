using System;
using UnityEngine;

namespace WarThunderClone
{
    [Serializable]
    internal sealed class WeaponEngagementRanges
    {
        [SerializeField] private WeaponType weapon = WeaponType.None;
        internal WeaponType Weapon => weapon;

        //m
        [Min(0f), SerializeField] private float engagementRange = 0f;
        internal float EngagementRange => engagementRange;

        [Min(0f), SerializeField] private float employmentRange = 0f;
        internal float EmploymentRange => employmentRange;

        //s
        [Min(0f), SerializeField] private float postLaunchCooldownSeconds = 20f;
        internal float PostLaunchCooldownSeconds => postLaunchCooldownSeconds;

        [SerializeField] private bool overrideRanges = false;
        internal bool OverrideRanges => overrideRanges;
    }
}