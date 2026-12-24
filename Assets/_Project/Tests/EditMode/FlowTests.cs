using GanimiKava.Content;
using GanimiKava.Gameplay;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    public class FlowTests
    {
        private ContentRegistry content;
        private Level level;

        [SetUp]
        public void SetUp()
        {
            content = new TestContent().Load().Registry;
            level = content.Levels["tutorial_01"];
        }

        private LevelFlow InStealth()
        {
            var flow = new LevelFlow(level, content.Ambush);
            flow.FinishScout();
            flow.StartStealth();
            return flow;
        }

        private static FlowFacts Fine() => new FlowFacts { HeroAlive = true };

        private static FlowFacts Escaping(float losses, bool squadsOut = true) =>
            new FlowFacts { HeroAlive = true, HeroInEscape = true, SquadsOut = squadsOut, EnemyLosses = losses };

        [Test]
        public void PhasesComeInOrder()
        {
            var flow = new LevelFlow(level, content.Ambush);
            Assert.IsFalse(flow.StartStealth(), "skipped the plan");
            flow.Spring(true);
            Assert.AreEqual(LevelPhase.Scout, flow.Phase);
            Assert.IsTrue(flow.FinishScout());
            Assert.IsTrue(flow.StartStealth());
            Assert.IsFalse(flow.Withdraw(), "withdrew before striking");
            flow.Spring(true);
            Assert.AreEqual(LevelPhase.Strike, flow.Phase);
            Assert.IsTrue(flow.Withdraw());
            Assert.AreEqual(LevelPhase.Withdraw, flow.Phase);
        }

        [Test]
        public void EscapingWithEnoughDamageWins()
        {
            var flow = InStealth();
            flow.Spring(true);
            flow.Tick(0.1f, Escaping(level.winEnemyLosses));
            Assert.IsTrue(flow.Won);
            Assert.AreEqual(LevelPhase.Result, flow.Phase);
        }

        [Test]
        public void RunningAwayAtOnceDoesNotWin()
        {
            var flow = InStealth();
            flow.Spring(true);
            flow.Tick(0.1f, Escaping(0f));
            Assert.AreEqual(FailReason.Abandoned, flow.Reason);
        }

        [Test]
        public void TheHeroWaitsForStragglers()
        {
            var flow = InStealth();
            flow.Spring(true);
            flow.Tick(1f, Escaping(1f, squadsOut: false));
            Assert.AreEqual(LevelPhase.Strike, flow.Phase);
            flow.Tick(content.Ambush.escapeWaitSeconds, Escaping(1f, squadsOut: false));
            Assert.IsTrue(flow.Won);
        }

        [Test]
        public void FailingWays()
        {
            var dead = InStealth();
            dead.Tick(0.1f, new FlowFacts());
            Assert.AreEqual(FailReason.Overrun, dead.Reason);

            var missed = InStealth();
            var gone = Fine();
            gone.ConvoyGone = true;
            missed.Tick(0.1f, gone);
            Assert.AreEqual(FailReason.Timeout, missed.Reason);

            var late = InStealth();
            late.Spring(false);
            var closing = Fine();
            closing.ReinforcementsArrived = true;
            late.Tick(content.Ambush.escapeGraceSeconds - 1f, closing);
            Assert.AreEqual(LevelPhase.Strike, late.Phase);
            late.Tick(2f, closing);
            Assert.AreEqual(FailReason.Timeout, late.Reason);
        }

        [Test]
        public void ARaidFailsWhenSpotted()
        {
            level.mode = LevelMode.Raid;
            var flow = InStealth();
            flow.Spring(false);
            Assert.AreEqual(FailReason.Spotted, flow.Reason);
        }

        [Test]
        public void HoldingThePass()
        {
            level.mode = LevelMode.HoldPass;
            level.holdSeconds = 10f;
            var flow = InStealth();
            flow.Spring(true);
            Assert.IsFalse(flow.Withdraw());
            flow.Tick(9f, Fine());
            Assert.AreEqual(LevelPhase.Strike, flow.Phase);
            flow.Tick(2f, Fine());
            Assert.IsTrue(flow.Won);

            var broken = InStealth();
            var leak = Fine();
            leak.Leaked = 1;
            broken.Tick(0.1f, leak);
            Assert.AreEqual(FailReason.Overrun, broken.Reason);
        }

        [Test]
        public void PlanStaysWithinBudget()
        {
            var plan = new PlanState(level, content, content.Difficulties["normal"]);
            Assert.AreEqual(110, plan.Budget);
            Assert.AreEqual("mavla_spearmen", plan.Cycle("west_bushes"));
            Assert.AreEqual("mavla_archers", plan.Cycle("west_bushes"));
            Assert.AreEqual(35, plan.Spent);
            Assert.AreEqual("mavla_spearmen", plan.Cycle("east_rocks"));
            Assert.AreEqual("rockslide", plan.Cycle("east_slope"));
            Assert.AreEqual(105, plan.Spent);
            Assert.IsNull(plan.Cycle("dry_grass"), "placed more than the budget allows");
            Assert.IsNull(plan.Cycle("east_slope"));
            Assert.AreEqual(65, plan.Spent);
            Assert.AreEqual("grass_fire", plan.Cycle("dry_grass"));
            CollectionAssert.DoesNotContain(plan.Options("road_bend"), "rockslide");
        }

        [Test]
        public void StarsAndRewards()
        {
            var normal = content.Difficulties["normal"];
            var tally = LevelScore.Totals(level, content, normal);
            Assert.AreEqual(10, tally.EnemiesTotal);
            Assert.AreEqual(48, tally.LootTotal);
            Assert.AreEqual(0, LevelScore.Stars(level.starGoals, tally), "nothing placed, nothing earned");

            tally.Loot = 30;
            tally.SquadStarted = 9;
            tally.SquadSurvived = 7;
            tally.Surprise = true;
            Assert.AreEqual(3, LevelScore.Stars(level.starGoals, tally));

            var reward = LevelScore.Rewards(level, content.Economy, normal, 3, 30);
            Assert.AreEqual(80 + 3 * 40 + 30, reward.hons);
            Assert.AreEqual(60 + 3 * 25, reward.xp);
            Assert.AreEqual(345, LevelScore.Rewards(level, content.Economy, content.Difficulties["hard"], 3, 30).hons);
        }
    }
}
