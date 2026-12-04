using Assets.Data.Items;
using Assets.Scripts.Core.Actions;
using Assets.Scripts.Core.Ticks;
using Assets.Scripts.Skills;
using Assets.Scripts.Skills.Woodcutting;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Collections.Tests.CoreCLR.TestJobs;
using UnityEngine;

namespace Assets.Scripts.Core.Save
{
    [DefaultExecutionOrder(-50)] // load before gameplay and UI scripts start

    public sealed class SaveManager : MonoBehaviour
    {
        [SerializeField, Tooltip("Used to turn saved item IDs back into item assets.")]
        private ItemDatabase itemDatabase;

        [SerializeField, Tooltip("Used to find the tree the player was cutting, for offline progress")]
        private TreeDatabase treeDatabase;

        [Header("Saving")]
        [SerializeField, Min(1)] private int autosaveEverySeconds = 60;
        [SerializeField] private string fileName = "save.json";

        [Header("Offline Progress")]
        [SerializeField, Min(0), Tooltip("The most time away that counts.")]
        private float maxOfflineHours = 24f;
        [SerializeField, Min(0), Tooltip("Ignore shorter absences (so quick restarts don't show a popup")]
        private int minimumOfflineSeconds = 30;

        private static SaveManager instance;
        private long autosaveIntervalTicks;

        // Delete Save() sets this so play mode doesn't immediately save again so we can wipe the current save:
        private bool savingDisabled;
        private string SavePath => Path.Combine(Application.persistentDataPath, fileName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatistics()
        {
            instance = null;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(this);
                return;
            }
            instance = this;
            autosaveIntervalTicks = (long)autosaveEverySeconds * TickSystem.TicksPerSecond;
            Load();
        }

        private void OnEnable()
        {
            if (instance == this) TickRunner.Ticks.Ticked += OnTicked;
        }

        private void OnDisable()
        {
            if (instance == this) TickRunner.Ticks.Ticked -= OnTicked;
        }

        private void OnTicked(long tick)
        {
            if (tick % autosaveIntervalTicks == 0) Save();
        }

        // For mobile users when minimising the game:
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Save();
        }

        // Closing the game (also runs in playmode in the editor):
        private void OnApplicationQuit()
        {
            Save();
        }

        [ContextMenu("Save Now")]
        public void Save()
        {
            if (savingDisabled) return;

            SaveData data = new SaveData
            {
                savedAtUtcTicks = DateTime.UtcNow.Ticks
            };

            // Save which skill and action is currently being done. Empty if idle:
            IGameAction current = ActionManager.Instance.CurrentAction;
            if (current != null)
            {
                data.activeSkill = current.Skill.ToString();
                data.activeActionId = current.Id;
            }

            foreach (KeyValuePair<ItemData, int> entry in Bank.Instance.Items)
            {
                data.bank.Add(new ItemEntry { id = entry.Key.Id, quantity = entry.Value });
            }

            foreach (Skill skill in SkillManager.Instance.All)
            {
                data.skills.Add(new SkillEntry { skill = skill.Type.ToString(), xp = skill.Xp });
            }

            string json = JsonUtility.ToJson(data, true); // true - nicely formatted and easy to read

            try
            {
                // Writes to a temp file first then swaps it in.
                // If the game crashes mid-game, the old save will be intact:
                string tempPath = SavePath + ".tmp";
                File.WriteAllText(tempPath, json);
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tempPath, SavePath);

                Debug.Log($"Game saved to {SavePath}");
            }
            catch (Exception e)
            {
                Debug.LogError($"Saving failed: {e.Message}");
            }
        }

        [ContextMenu("Load Now")]
        public void Load()
        {
            if (!File.Exists(SavePath))
            {
                Debug.Log("No save file yet, starting a new game");
                return;
            }

            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            }
            catch (Exception e)
            {
                try { File.Copy(SavePath, SavePath + ".broken", overwrite: true); }
                catch (Exception copyError) { Debug.LogError($"Couldn't back up the damaged save: {copyError.Message}"); }

                Debug.LogError($"Save file is damaged, starting a new game. A copy was kept as {fileName}.broken. ({e.Message})");
                return;
            }

            if (data == null) return;

            // Bank: turn each saved ID back into its ItemData asset:
            Bank bank = Bank.Instance;
            bank.Clear();

            foreach (ItemEntry entry in data.bank)
            {
                if (itemDatabase.TryGet(entry.id, out ItemData item))
                {
                    bank.Add(item, entry.quantity);
                }
                else
                {
                    Debug.LogWarning($"Save contains an unknown item '{entry.id}', skipping it");
                }
            }

            // Skills: turn each saved ("Woodcutting") back into a skilltype:
            foreach (SkillEntry entry in data.skills)
            {
                if (Enum.TryParse(entry.skill, out SkillType type))
                {
                    SkillManager.Instance.Get(type).SetXp(entry.xp);
                }
                else
                {
                    Debug.LogWarning($"Save contains an unknown skill '{entry.skill}', skipping it.");
                }
            }

            Debug.Log("Game loaded.");

            ApplyOfflineProgress(data);
        }

        // If the player was doing something when they left, catch up on the time they had away offline:
        private void ApplyOfflineProgress(SaveData data)
        {
            if (string.IsNullOrEmpty(data.activeSkill)) return;
            if (data.savedAtUtcTicks <= 0) return;

            DateTime savedAt = new DateTime(data.savedAtUtcTicks, DateTimeKind.Utc);
            TimeSpan timeAway = DateTime.UtcNow - savedAt;

            if (timeAway.TotalSeconds < minimumOfflineSeconds) return; // catches if the clock was moved backwards

            RunOfflineProgress(data.activeSkill, data.activeActionId, timeAway);
        }

        private void RunOfflineProgress(string skillName, string actionId, TimeSpan timeAway)
        {
            TimeSpan max = TimeSpan.FromHours(maxOfflineHours);
            bool wasCapped = timeAway > max;
            if (wasCapped) timeAway = max;

            IGameAction action = CreateAction(skillName, actionId);
            if (action == null)
            {
                Debug.LogWarning($"No offline progress: couldn't find '{actionId}' for skill '{skillName}'.");
                return;
            }

            OfflineReport report = OfflineProgress.Run(action, timeAway, wasCapped);

            // Save with the new time, otherwise if the game closed before the next autosave, the same time away would be rewarded twice:
            Save();
        }

        private IGameAction CreateAction(string skillName, string actionId)
        {
            if (!Enum.TryParse(skillName, out SkillType skill)) return null;

            switch (skill)
            {
                case SkillType.Woodcutting:
                    return treeDatabase.TryGet(actionId, out TreeData tree) ? new WoodcuttingAction(tree) : null;

                // add other skills here when they are created...

                default:
                    return null;
            }
        }

        [ContextMenu("Simulate 2 Hours Away:")]
        private void TestTwoHoursAway()
        {
            IGameAction current = ActionManager.Instance.CurrentAction;
            if (current == null)
            {
                Debug.LogWarning("Start cutting a tree first, then try again.");
                return;
            }

            ActionManager.Instance.StopAction(); // return idle when you open the game after closing it
            RunOfflineProgress(current.Skill.ToString(), current.Id, TimeSpan.FromHours(2));
        }

        [ContextMenu("Delete Save")]
        private void DeleteSave()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            savingDisabled = true;
            Debug.Log("Save file deleted, and saving is off until play mode restarts. Restart play for a fresh game.");
        }

#if UNITY_EDITOR
        [ContextMenu("Show Save File")]
        private void ShowSaveFile()
        {
            UnityEditor.EditorUtility.RevealInFinder(SavePath);
        }
#endif
    }
}