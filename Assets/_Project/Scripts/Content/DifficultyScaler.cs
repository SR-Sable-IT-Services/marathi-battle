using System;

namespace GanimiKava.Content
{
    public static class DifficultyScaler
    {
        /// <summary>A group that exists on Normal never disappears on Easy.</summary>
        public static int EnemyCount(int baseCount, DifficultyProfile d) =>
            baseCount <= 0 ? 0 : Math.Max(1, Round(baseCount * d.enemyCountMultiplier));

        public static int PlanBudget(int baseBudget, DifficultyProfile d) => Math.Max(0, Round(baseBudget * d.budgetMultiplier));

        public static float ReinforcementSeconds(float seconds, DifficultyProfile d) => seconds * d.reinforcementTimeMultiplier;

        public static float DamageTaken(float damage, DifficultyProfile d) => damage * d.damageTakenMultiplier;

        public static float VisionRange(float range, DifficultyProfile d, Condition c) =>
            range * d.visionRangeMultiplier * c.visionRangeMultiplier;

        public static float ReactionSeconds(float seconds, DifficultyProfile d) => seconds * d.reactionTimeMultiplier;

        public static float Accuracy(float accuracy, DifficultyProfile d) =>
            Math.Min(1f, Math.Max(0f, accuracy * d.accuracyMultiplier));

        public static float AlertRate(float rate, DifficultyProfile d) => rate * d.alertSpeedMultiplier;

        public static int Hons(int hons, DifficultyProfile d) => Round(hons * d.honsMultiplier);

        private static int Round(float value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }
}
