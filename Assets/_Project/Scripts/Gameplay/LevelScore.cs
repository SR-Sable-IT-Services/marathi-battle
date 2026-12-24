using System;
using System.Collections.Generic;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    /// <summary>What happened in a level, counted for stars and rewards.</summary>
    public struct Tally
    {
        public int Loot, LootTotal, EnemiesDefeated, EnemiesTotal, SquadStarted, SquadSurvived;
        /// <summary>The ambush began before the enemy raised the alarm.</summary>
        public bool Surprise;

        public float EnemyLosses => EnemiesTotal > 0 ? Math.Min(1f, (float)EnemiesDefeated / EnemiesTotal) : 0f;
    }

    public static class LevelScore
    {
        /// <summary>The convoy's size and loot on this difficulty; reinforcements do not count.</summary>
        public static Tally Totals(Level level, ContentRegistry content, DifficultyProfile difficulty)
        {
            var tally = new Tally();
            foreach (var wave in level.waves)
                foreach (var group in wave.groups)
                {
                    var count = DifficultyScaler.EnemyCount(group.count, difficulty);
                    tally.EnemiesTotal += count;
                    tally.LootTotal += count * content.Units[group.unitId].loot;
                }
            return tally;
        }

        public static bool Met(StarGoal goal, in Tally t)
        {
            switch (goal.type)
            {
                case StarGoalType.LootCollected:
                    return t.LootTotal > 0 && Fraction(t.Loot, t.LootTotal) >= goal.threshold;
                case StarGoalType.EnemyLosses:
                    return t.EnemyLosses >= goal.threshold;
                case StarGoalType.UnitsSurvived:
                    // Leaving every squad at home does not count as keeping them safe.
                    return t.SquadStarted > 0 && Fraction(t.SquadSurvived, t.SquadStarted) >= goal.threshold;
                default:
                    return t.Surprise;
            }
        }

        public static int Stars(IReadOnlyList<StarGoal> goals, in Tally tally)
        {
            var stars = 0;
            foreach (var goal in goals)
                if (Met(goal, tally)) stars++;
            return stars;
        }

        public static Reward Rewards(Level level, Economy economy, DifficultyProfile difficulty, int stars, int loot)
        {
            var hons = level.reward.hons + stars * economy.honsPerStar + loot * economy.honsPerLootPoint;
            return new Reward
            {
                hons = DifficultyScaler.Hons((int)Math.Round(hons), difficulty),
                xp = level.reward.xp + stars * economy.xpPerStar
            };
        }

        private static float Fraction(int part, int whole) => (float)part / whole;
    }
}
