using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GanimiKava.Content;

namespace GanimiKava.Meta
{
    /// <summary>One level with a twist, the same for a given day, and the streak for doing it.</summary>
    public static class Daily
    {
        public sealed class Variant
        {
            public string date;
            public string levelId;
            public string conditionId;
            public float enemyMultiplier;
        }

        public static string Today(DateTime now) => now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>Chosen from the pool's levels the player has opened; the tutorial stands in if none.</summary>
        public static Variant For(ContentRegistry content, SaveData save, string date)
        {
            var challenge = content.Daily;
            var open = challenge.levelPool.Where(id => Campaign.IsOpen(content, save, id)).ToList();
            if (open.Count == 0) open.Add(Campaign.Levels(content)[0]);

            return new Variant
            {
                date = date,
                levelId = Pick(open, date + "level"),
                conditionId = Pick(challenge.conditionIds, date + "condition"),
                enemyMultiplier = Pick(challenge.enemyMultipliers, date + "enemies")
            };
        }

        public static bool Done(SaveData save, string date) => string.CompareOrdinal(save.daily.lastDate, date) >= 0;

        /// <summary>The streak as it stands on a date: broken once a whole day is missed.</summary>
        public static int Streak(SaveData save, string date) =>
            save.daily.lastDate == date || save.daily.lastDate == DayBefore(date) ? Math.Max(0, save.daily.streak) : 0;

        /// <returns>The hons earned; 0 if this day (or a later one) was already counted.</returns>
        public static int Complete(DailyChallenge challenge, SaveData save, string date)
        {
            if (Done(save, date)) return 0;
            save.daily.streak = Streak(save, date) + 1;
            save.daily.lastDate = date;

            var bonus = challenge.streakBonusHons;
            return challenge.rewardHons + (bonus.Count == 0 ? 0 : bonus[Math.Min(save.daily.streak, bonus.Count) - 1]);
        }

        private static string DayBefore(string date) =>
            DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            && day > DateTime.MinValue.AddDays(1)
                ? Today(day.AddDays(-1))
                : null;

        // Its own hash, because string.GetHashCode differs from run to run.
        private static T Pick<T>(IReadOnlyList<T> options, string seed)
        {
            var hash = 2166136261u;
            foreach (var c in seed) hash = unchecked((hash ^ c) * 16777619u);
            return options[(int)(hash % (uint)options.Count)];
        }
    }
}
