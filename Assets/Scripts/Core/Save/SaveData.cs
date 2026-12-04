using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.Core.Save
{
    [Serializable]
    public sealed class SaveData
    {
        // Change this so old saves can be updated to new saves
        public int version = 1;
        // What time this was saved (DateTime.UtcNow.Ticks)
        public long savedAtUtcTicks;

        // Skill of the action running when saved ("Woodcutting" or "Firemaking"), or empty if idle. Only used for offline progress:
        public string activeSkill;

        // ID of what action was doing ("Oak_tree" or "Copper_Vein"). Only used for offline progress:
        public string activeActionId;

        public List<ItemEntry> bank = new List<ItemEntry>();
        public List<SkillEntry> skills = new List<SkillEntry>();
    }

    // One item in the saved bank, e.g. "oak_logs" x18
    [Serializable]
    public sealed class ItemEntry
    {
        public string id;
        public int quantity;
    }

    // One saved skill, e.g. "Woodcutting" with 1,200 XP
    [Serializable]
    public sealed class SkillEntry
    {
        public string skill;
        public int xp;
    }
}