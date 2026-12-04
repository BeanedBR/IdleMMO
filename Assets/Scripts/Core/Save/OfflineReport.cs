using System;
using System.Collections.Generic;
using Assets.Data.Items;
using Assets.Scripts.Skills;
using NUnit.Framework;
using UnityEngine;

namespace Assets.Scripts.Core.Save
{
    public sealed class OfflineReport
    {
        public TimeSpan TimeAway;
        public bool WasCapped;      // true if the time away was cut down to the maximum
        public string ActionName;   // e.g. "Woodcutting: Oak Tree"

        public readonly List<ItemGain> Items = new List<ItemGain>();
        public readonly List<SkillGain> Skills = new List<SkillGain>();

        // did the player get anything? (No need to show an empty summary)
        public bool HasGains => Items.Count > 0 || Skills.Count > 0;
    }

    // +1,800 Normal Logs:
    public sealed class ItemGain
    {
        public ItemData Item;
        public int Amount;
    }

    // +20,000 Woodcutting XP, Level 31 -> **?
    public sealed class SkillGain
    {
        public SkillType Skill;
        public int Xp;
        public int OldLevel;
        public int NextLevel;
    }
}