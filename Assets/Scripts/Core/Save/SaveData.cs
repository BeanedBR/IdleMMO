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
        // ID of the tree being cut when saved
        public string activeTreeId;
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