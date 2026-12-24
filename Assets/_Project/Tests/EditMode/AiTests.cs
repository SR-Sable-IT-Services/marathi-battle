using GanimiKava.Content;
using GanimiKava.Gameplay;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    public class AiTests
    {
        private const float Step = 0.1f;
        private static readonly Vec3 Origin = new Vec3(0, 0, 0);
        private static readonly Vec3 Ahead = new Vec3(0, 0, 1);
        private AiTuning tuning;
        private ContentRegistry content;

        [SetUp]
        public void SetUp()
        {
            content = new TestContent().Load().Registry;
            tuning = content.Ai;
        }

        private float See(Vec3 target, float concealment = 0f, bool scout = false, bool torches = false) =>
            Vision.Strength(Origin, Ahead, target, 20f, 90f, concealment, scout, torches, tuning);

        private EnemyBrain Brain(string behavior) =>
            new EnemyBrain(tuning, content.Behaviors[behavior], 1f, 1f, 2f, 1f);

        private static Intent Run(EnemyBrain brain, float seconds, Senses senses)
        {
            var intent = default(Intent);
            for (var t = 0f; t < seconds - 0.001f; t += Step) intent = brain.Tick(Step, senses);
            return intent;
        }

        private static Senses Seeing(float z) => new Senses { Seen = 1f, SeenAt = new Vec3(0, 0, z) };

        [Test]
        public void VisionConeRangeAndCover()
        {
            var near = See(new Vec3(0, 0, 5));
            Assert.Greater(near, See(new Vec3(0, 0, 15)));
            Assert.AreEqual(0f, See(new Vec3(0, 0, 25)), "beyond range");
            Assert.AreEqual(0f, See(new Vec3(0, 0, -10)), "behind");
            Assert.Greater(See(new Vec3(0, 0, -1)), 0f, "right behind is sensed");
            Assert.AreEqual(near * 0.2f, See(new Vec3(0, 0, 5), 0.8f), 0.001f);
            Assert.Greater(See(new Vec3(0, 0, 5), 0.8f, scout: true), See(new Vec3(0, 0, 5), 0.8f));
            Assert.Greater(See(new Vec3(0, 0, 4), 0.8f, torches: true), See(new Vec3(0, 0, 4), 0.8f));
        }

        [Test]
        public void SuspicionComesBeforeAlarm()
        {
            var brain = Brain("soldier");
            var intent = Run(brain, 0.5f, Seeing(10));
            Assert.AreEqual(AlertState.Suspicious, brain.State);
            Assert.AreEqual(IntentKind.Watch, intent.Kind);
            Run(brain, 0.6f, Seeing(10));
            Assert.AreEqual(AlertState.Alarmed, brain.State);
        }

        [Test]
        public void AGlimpseIsForgotten()
        {
            var brain = Brain("soldier");
            Run(brain, 0.5f, Seeing(10));
            Run(brain, tuning.searchSeconds + 3f, default);
            Assert.AreEqual(AlertState.Unaware, brain.State);
            Assert.AreEqual(IntentKind.Patrol, brain.Tick(Step, default).Kind);
        }

        [Test]
        public void ANoiseIsInvestigated()
        {
            var brain = Brain("soldier");
            var intent = brain.Tick(Step, new Senses { Heard = true, HeardAt = new Vec3(4, 0, 4) });
            Assert.AreEqual(AlertState.Suspicious, brain.State);
            Assert.AreEqual(IntentKind.MoveTo, intent.Kind);
            Assert.AreEqual(4f, intent.Destination.X);
        }

        [Test]
        public void SuspicionLastsUntilTheSpotIsChecked()
        {
            var brain = Brain("soldier");
            brain.Tick(Step, new Senses { Heard = true, HeardAt = new Vec3(0, 0, 10) });
            Run(brain, 4f, default);
            Assert.AreEqual(AlertState.Suspicious, brain.State, "gave up on the way");
            Run(brain, 3f, new Senses { Position = new Vec3(0, 0, 10) });
            Assert.AreEqual(AlertState.Unaware, brain.State);
        }

        [Test]
        public void LosingSightLeadsToASearchThenBackToPatrol()
        {
            var brain = Brain("soldier");
            brain.Alarm(new Vec3(0, 0, 10));
            Run(brain, tuning.loseSightSeconds + 0.1f, default);
            Assert.AreEqual(AlertState.Searching, brain.State);
            Run(brain, tuning.searchSeconds + 0.2f, default);
            Assert.AreEqual(AlertState.Unaware, brain.State);
        }

        [Test]
        public void AttacksInReachAndChasesOutOfIt()
        {
            var brain = Brain("soldier");
            brain.Alarm(new Vec3(0, 0, 1.5f));
            Assert.AreEqual(IntentKind.Attack, brain.Tick(Step, Seeing(1.5f)).Kind);
            Assert.AreEqual(IntentKind.MoveTo, brain.Tick(Step, Seeing(12)).Kind);
        }

        [Test]
        public void FlankersGoWideAndCartsRunAway()
        {
            var flanker = Brain("flanker");
            flanker.Alarm(new Vec3(0, 0, 20));
            Assert.AreEqual(tuning.flankMetres, flanker.Tick(Step, Seeing(20)).Destination.X, 0.001f);

            var cart = Brain("convoy");
            cart.Alarm(new Vec3(0, 0, 3));
            var intent = cart.Tick(Step, Seeing(3));
            Assert.AreEqual(IntentKind.Flee, intent.Kind);
            Assert.Less(intent.Destination.Z, 0f);
        }

        [Test]
        public void OnlySomeFearFire()
        {
            var senses = new Senses { Fire = true, FireAt = new Vec3(3, 0, 0) };
            var beast = Brain("war_beast").Tick(Step, senses);
            Assert.AreEqual(IntentKind.Flee, beast.Kind);
            Assert.Less(beast.Destination.X, 0f);
            Assert.AreEqual(IntentKind.Patrol, Brain("soldier").Tick(Step, senses).Kind);
        }

        [Test]
        public void HelpIsCalledOnceAfterADelay()
        {
            var brain = Brain("soldier");
            brain.Alarm(new Vec3(0, 0, 5));
            Assert.IsFalse(brain.TakeCallForHelp());
            Run(brain, tuning.callDelaySeconds + 0.1f, Seeing(5));
            Assert.IsTrue(brain.TakeCallForHelp());
            Assert.IsFalse(brain.TakeCallForHelp());
        }

        [Test]
        public void ReinforcementClockExpiresOnce()
        {
            var clock = new AlarmClock(1f);
            Assert.IsFalse(clock.Tick(5f), "ran before the alarm");
            clock.Start();
            Assert.IsFalse(clock.Tick(0.5f));
            Assert.IsTrue(clock.Tick(0.6f));
            Assert.IsFalse(clock.Tick(1f));
            Assert.IsTrue(clock.Expired);
        }

        [Test]
        public void EnemiesNeedAKnownBehavior()
        {
            var broken = new TestContent();
            broken.Replace("units.json", "\"behaviorId\": \"soldier\"", "\"behaviorId\": \"poet\"");
            Assert.IsFalse(broken.Load().Success);
        }
    }
}
