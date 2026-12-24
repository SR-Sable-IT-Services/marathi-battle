using System;
using System.Collections.Generic;
using System.Linq;
using GanimiKava.Content;

namespace GanimiKava.Meta
{
    /// <summary>What a finished level hands to the meta game.</summary>
    public sealed class LevelReport
    {
        public string levelId;
        public string difficultyId;
        public bool won;
        /// <summary>The ambush caught the enemy unaware.</summary>
        public bool surprise;
        public int stars;
        public int hons;
        public int xp;
        public int enemiesDefeated;
        public int loot;
        public int trapsUsed;
        /// <summary>Set for the daily challenge: yyyy-MM-dd.</summary>
        public string dailyDate;
    }

    public sealed class Gains
    {
        public int hons;
        public int xp;
        public int dailyHons;
        /// <summary>Null unless a new rank was reached.</summary>
        public Rank newRank;
        public readonly List<Achievement> achievements = new List<Achievement>();
    }

    public static class Rewards
    {
        /// <summary>Adds a finished level to the save. The caller writes the file.</summary>
        public static Gains Apply(ContentRegistry content, SaveData save, LevelReport report)
        {
            var gains = new Gains();
            var before = Progression.RankFor(content, save.xp);

            if (report.won)
            {
                // The daily variant is not the campaign level, so it opens nothing.
                if (report.dailyDate == null) save.RecordClear(report.levelId, report.difficultyId, report.stars);
                gains.hons = report.hons;
                gains.xp = report.xp;
                if (report.difficultyId != null && content.Difficulties.TryGetValue(report.difficultyId, out var difficulty)
                    && difficulty.badgeId != null && !save.badges.Contains(difficulty.badgeId))
                    save.badges.Add(difficulty.badgeId);
                if (report.dailyDate != null) gains.dailyHons = Daily.Complete(content.Daily, save, report.dailyDate);
            }

            foreach (var achievement in content.Achievements.Values.OrderBy(a => a.id, StringComparer.Ordinal))
            {
                save.achievementProgress.TryGetValue(achievement.id, out var had);
                if (had >= achievement.target) continue;

                var now = Math.Min(achievement.target, Progress(achievement, had, save, report));
                if (now <= 0) continue;
                save.achievementProgress[achievement.id] = now;
                if (now < achievement.target) continue;

                gains.achievements.Add(achievement);
                gains.hons += achievement.rewardHons;
            }

            save.hons += gains.hons + gains.dailyHons;
            save.xp += gains.xp;
            var after = Progression.RankFor(content, save.xp);
            if (after != before) gains.newRank = after;
            return gains;
        }

        private static int Progress(Achievement achievement, int had, SaveData save, LevelReport report)
        {
            switch (achievement.stat)
            {
                case AchievementStat.LevelsCleared:
                    return save.levels.Count(l => l.Value.Values.Any(r => r.cleared));
                case AchievementStat.EnemiesDefeated: return had + report.enemiesDefeated;
                case AchievementStat.TrapsUsed: return had + report.trapsUsed;
                case AchievementStat.LootCollected: return had + (report.won ? report.loot : 0);
                case AchievementStat.UnspottedClears: return had + (report.won && report.surprise ? 1 : 0);
                default: return had;
            }
        }
    }
}
