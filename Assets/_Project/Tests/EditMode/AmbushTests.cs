using System.Collections.Generic;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    public class AmbushTests
    {
        private ContentRegistry content;
        private AmbushTuning tuning;

        [SetUp]
        public void SetUp()
        {
            content = new TestContent().Load().Registry;
            tuning = content.Ambush;
        }

        private Intent Decide(SquadOrder order, bool sprung, float enemyZ, bool ranged = false, float z = 0f)
        {
            var senses = new SquadSenses
            {
                Position = new Vec3(0, 0, z), Post = new Vec3(0, 0, 0), Escape = new Vec3(-30, 0, 0),
                HasEnemy = true, Enemy = new Vec3(0, 0, enemyZ)
            };
            return SquadBrain.Decide(order, sprung, senses, ranged ? 20f : 2f, ranged, 1f, tuning, 1.5f);
        }

        [Test]
        public void NobodyMovesBeforeTheAmbush()
        {
            Assert.AreEqual(IntentKind.Watch, Decide(SquadOrder.Attack, false, 1f).Kind);
            var back = Decide(SquadOrder.Hold, false, 1f, z: 8f);
            Assert.AreEqual(IntentKind.MoveTo, back.Kind);
            Assert.AreEqual(0f, back.Destination.Z);
        }

        [Test]
        public void EachOrderDoesItsOwnThing()
        {
            Assert.AreEqual(IntentKind.Watch, Decide(SquadOrder.Hold, true, 15f).Kind, "spearmen left their post");
            Assert.AreEqual(IntentKind.Attack, Decide(SquadOrder.Hold, true, 15f, ranged: true).Kind);
            Assert.AreEqual(IntentKind.MoveTo, Decide(SquadOrder.Attack, true, 15f).Kind);
            Assert.AreEqual(IntentKind.Attack, Decide(SquadOrder.Attack, true, 1.5f).Kind);
            Assert.AreEqual(tuning.squadFlankMetres, Decide(SquadOrder.Flank, true, 25f).Destination.X, 0.001f);
            Assert.AreEqual(-30f, Decide(SquadOrder.Retreat, true, 1f).Destination.X);
        }

        [Test]
        public void TheAmbushSpringsOnceAndRemembersSurprise()
        {
            var ambush = new Ambush();
            Assert.IsTrue(ambush.Spring(false));
            Assert.IsFalse(ambush.Spring(true));
            Assert.IsTrue(ambush.Surprise);
        }

        [Test]
        public void SlowMotionEasesBackToNormal()
        {
            var slow = new SlowMotion(tuning);
            Assert.AreEqual(1f, slow.Tick(0.1f));
            slow.Start();
            Assert.AreEqual(tuning.slowScale, slow.Tick(0.1f));
            var halfway = slow.Tick(tuning.slowSeconds - 0.1f + tuning.slowEaseSeconds / 2f);
            Assert.Greater(halfway, tuning.slowScale);
            Assert.Less(halfway, 1f);
            Assert.AreEqual(1f, slow.Tick(tuning.slowEaseSeconds));
        }

        [Test]
        public void RocksStrikeOnceAfterAWarning()
        {
            var timer = new TrapTimer(content.Traps["rockslide"]);
            Assert.IsTrue(timer.Pull());
            Assert.IsFalse(timer.Pull());
            Assert.IsFalse(timer.Tick(0.1f).Struck);
            var tick = timer.Tick(5f);
            Assert.IsTrue(tick.Struck && tick.Ended);
            Assert.AreEqual(TrapPhase.Spent, timer.Phase);
            Assert.IsFalse(timer.Tick(1f).Struck);
        }

        [Test]
        public void FireBurnsTheSameAtAnyFrameRate()
        {
            var fire = content.Traps["grass_fire"];
            foreach (var frame in new[] { 1f / 30f, 1f / 60f, 0.7f })
            {
                var timer = new TrapTimer(fire);
                timer.Pull();
                var total = 0f;
                for (var t = 0f; t < fire.delaySeconds + fire.durationSeconds + 2f; t += frame) total += timer.Tick(frame).Burn;
                Assert.AreEqual(fire.damage * fire.durationSeconds, total, fire.damage + 0.01f, $"frame {frame}");
            }
        }

        [Test]
        public void TheTrapWithTheMostEnemiesIsChosen()
        {
            var traps = new List<Vec3> { new Vec3(0, 0, 0), new Vec3(20, 0, 0) };
            var radii = new List<float> { 5f, 5f };
            var ready = new List<bool> { true, true };
            var enemies = new List<Vec3> { new Vec3(19, 0, 0), new Vec3(21, 0, 0), new Vec3(1, 0, 0) };
            var hero = new Vec3(0, 0, 0);

            Assert.AreEqual(1, TrapTimer.Choose(traps, radii, ready, enemies, hero));
            Assert.AreEqual(0, TrapTimer.Choose(traps, radii, ready, new List<Vec3>(), hero));
            ready[1] = false;
            Assert.AreEqual(0, TrapTimer.Choose(traps, radii, ready, enemies, hero));
            ready[0] = false;
            Assert.AreEqual(-1, TrapTimer.Choose(traps, radii, ready, enemies, hero));
        }
    }
}
