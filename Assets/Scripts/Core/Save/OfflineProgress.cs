using Assets.Data.Items;
using Assets.Scripts.Core.Actions;
using Assets.Scripts.Core.Ticks;
using Assets.Scripts.Skills;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.Core.Save
{
    public static class OfflineProgress
    {
        public static OfflineReport Run(IGameAction action, TimeSpan timeAway, bool wasCapped)
        {
            OfflineReport report = new OfflineReport
            {
                TimeAway = timeAway,
                WasCapped = wasCapped,
                ActionName = action.Name
            };

            if (!action.CanStart(out string reason))
            {
                Debug.Log($"No offline progress for {action.Name}: {reason}");
                return report;
            }

            // Remember everything before, to work out what has changed:
            Dictionary<ItemData, int> itemsBefore = new Dictionary<ItemData, int>();
            foreach (KeyValuePair<ItemData, int> entry in Bank.Instance.Items)
            {
                itemsBefore[entry.Key] = entry.Value;
            }

            Dictionary<SkillType, int> xpBefore = new Dictionary<SkillType, int>();
            Dictionary<SkillType, int> levelBefore = new Dictionary<SkillType, int>();
            foreach (Skill skill in SkillManager.Instance.All)
            {
                xpBefore[skill.Type] = skill.Xp;
                levelBefore[skill.Type] = skill.Level;
            }

            // Run every missed tick:
            long ticks = (long)(timeAway.TotalSeconds * TickSystem.TicksPerSecond);

            action.Start();
            for (long i = 0; i < ticks; i++)
            {
                action.Tick();
            }
            action.Stop();

            // Compare after with before:
            foreach (KeyValuePair<ItemData, int> entry in Bank.Instance.Items)
            {
                itemsBefore.TryGetValue(entry.Key, out int before); // 0 if the player had none before
                int gained = entry.Value - before;
                if (gained > 0) report.Items.Add(new ItemGain { Item = entry.Key, Amount = gained });
            }

            foreach (Skill skill in SkillManager.Instance.All)
            {
                int xpGained = skill.Xp - xpBefore[skill.Type];
                if (xpGained > 0)
                {
                    report.Skills.Add(new SkillGain
                    {
                        Skill = skill.Type,
                        Xp = xpGained,
                        OldLevel = levelBefore[skill.Type],
                        NextLevel = skill.Level
                    });
                }
            }

            return report;
        }
    }
}