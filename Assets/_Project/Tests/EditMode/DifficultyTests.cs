using GanimiKava.Content;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    public class DifficultyTests
    {
        private static readonly DifficultyProfile Profile = new DifficultyProfile
        {
            enemyCountMultiplier = 1.35f, budgetMultiplier = 0.85f, reinforcementTimeMultiplier = 0.8f,
            damageTakenMultiplier = 1.3f, visionRangeMultiplier = 1.5f, accuracyMultiplier = 2f, honsMultiplier = 1.5f
        };

        [Test]
        public void CountsBudgetAndHonsRound()
        {
            Assert.AreEqual(11, DifficultyScaler.EnemyCount(8, Profile));
            Assert.AreEqual(0, DifficultyScaler.EnemyCount(0, Profile));
            Assert.AreEqual(94, DifficultyScaler.PlanBudget(110, Profile));
            Assert.AreEqual(120, DifficultyScaler.Hons(80, Profile));
        }

        [Test]
        public void AGroupNeverDisappears()
        {
            var tiny = new DifficultyProfile { enemyCountMultiplier = 0.1f };
            Assert.AreEqual(1, DifficultyScaler.EnemyCount(1, tiny));
        }

        [Test]
        public void TimingDamageVisionAndAccuracyScale()
        {
            var fog = new Condition { visionRangeMultiplier = 0.5f };
            Assert.AreEqual(96f, DifficultyScaler.ReinforcementSeconds(120f, Profile), 0.001f);
            Assert.AreEqual(13f, DifficultyScaler.DamageTaken(10f, Profile), 0.001f);
            Assert.AreEqual(15f, DifficultyScaler.VisionRange(20f, Profile, fog), 0.001f);
            Assert.AreEqual(1f, DifficultyScaler.Accuracy(0.7f, Profile), 0.001f);
        }
    }
}
