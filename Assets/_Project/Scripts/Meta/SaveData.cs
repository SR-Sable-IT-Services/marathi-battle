using System;
using System.Collections.Generic;

namespace GanimiKava.Meta
{
    // Keyed by content ids. Ids the app does not know are kept, so server content never breaks progress.
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int hons;
        public int xp;
        public Dictionary<string, Dictionary<string, LevelRecord>> levels = new Dictionary<string, Dictionary<string, LevelRecord>>();
        public Dictionary<string, int> upgrades = new Dictionary<string, int>();
        public List<string> unlockedUnits = new List<string>();
        public List<string> badges = new List<string>();
        public Dictionary<string, int> achievementProgress = new Dictionary<string, int>();
        public DailyRecord daily = new DailyRecord();
        public Settings settings = new Settings();

        /// <summary>Keeps the best result.</summary>
        public void RecordClear(string levelId, string difficultyId, int stars)
        {
            if (!levels.TryGetValue(levelId, out var byDifficulty))
                levels[levelId] = byDifficulty = new Dictionary<string, LevelRecord>();
            if (!byDifficulty.TryGetValue(difficultyId, out var record))
                byDifficulty[difficultyId] = record = new LevelRecord();

            record.cleared = true;
            record.stars = Math.Max(record.stars, stars);
        }

        public bool IsCleared(string levelId, string difficultyId) =>
            levels.TryGetValue(levelId, out var byDifficulty)
            && byDifficulty.TryGetValue(difficultyId, out var record)
            && record.cleared;

        /// <param name="unlockAfter">The profile's unlockAfter; null means always open.</param>
        public bool IsDifficultyUnlocked(string levelId, string unlockAfter) =>
            unlockAfter == null || IsCleared(levelId, unlockAfter);
    }

    public sealed class LevelRecord
    {
        public bool cleared;
        public int stars;
    }

    public sealed class DailyRecord
    {
        /// <summary>yyyy-MM-dd, empty if never played.</summary>
        public string lastDate = "";
        public int streak;
    }

    public sealed class Settings
    {
        public string language = "mr";
        public float sensitivity = 1f;
        public bool aimAssist = true;
        public string graphics = "medium";
        public int targetFps = 60;
        public float musicVolume = 0.8f;
        public float sfxVolume = 1f;
        public bool haptics = true;
        public bool killCam = true;
        public Dictionary<string, ControlPlacement> controlLayout = new Dictionary<string, ControlPlacement>();
    }

    public sealed class ControlPlacement
    {
        public float x;
        public float y;
        public float scale = 1f;
    }
}
