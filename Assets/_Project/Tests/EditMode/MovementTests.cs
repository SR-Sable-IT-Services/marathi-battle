using System.Collections.Generic;
using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Gameplay;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    public class MovementTests
    {
        private const float Step = 0.02f;
        private PlayerTuning tuning;
        private HeroMovement hero;
        private PlayerInputState input;

        [SetUp]
        public void SetUp()
        {
            tuning = new TestContent().Load().Registry.Player;
            hero = new HeroMovement(tuning, new UnitStats { speed = 5f, stamina = 100f });
            input = new PlayerInputState();
        }

        private MoveResult Run(float seconds)
        {
            var result = default(MoveResult);
            for (var i = 0; i < (int)(seconds / Step + 0.5f); i++)
            {
                result = hero.Tick(Step, input);
                input.ClearFrame();
            }
            return result;
        }

        [Test]
        public void DiagonalIsNoFasterThanStraight()
        {
            input.KeyX = input.KeyY = 1f;
            Assert.AreEqual(5f, Run(Step).Speed, 0.001f);
        }

        [Test]
        public void CrouchTogglesAndSlows()
        {
            input.KeyY = 1f;
            input.CrouchPressed = true;
            Assert.AreEqual(5f * tuning.crouchMultiplier, Run(Step).Speed, 0.001f);
            input.CrouchPressed = true;
            Assert.AreEqual(5f, Run(Step).Speed, 0.001f);
        }

        [Test]
        public void SprintDrainsStopsAndRecovers()
        {
            input.KeyY = 1f;
            input.KeySprint = true;
            Assert.IsTrue(Run(1f).Sprinting);
            Assert.Less(hero.Stamina.Current, 100f);

            Run(100f / tuning.sprintStaminaPerSecond);
            Assert.IsFalse(Run(Step).Sprinting, "sprinting with no stamina");

            input.KeySprint = false;
            Run(10f);
            Assert.AreEqual(100f, hero.Stamina.Current, 0.001f);
        }

        [Test]
        public void StandingStillDoesNotCostStamina()
        {
            input.KeySprint = true;
            Run(2f);
            Assert.AreEqual(100f, hero.Stamina.Current, 0.001f);
        }

        [Test]
        public void DodgeCoversItsDistanceAtAnyFrameRate()
        {
            foreach (var frame in new[] { 1f / 30f, 1f / 60f, 0.15f })
            {
                SetUp();
                input.KeyY = 1f;
                input.DodgePressed = true;
                var distance = 0f;
                while (true)
                {
                    var move = hero.Tick(frame, input);
                    input.ClearFrame();
                    if (!move.Dodging) break;
                    distance += move.Speed * frame;
                }
                Assert.AreEqual(tuning.dodgeDistance, distance, 0.01f, $"frame {frame}");
            }
        }

        [Test]
        public void DodgeNeedsStamina()
        {
            hero.Stamina.Drain(100f - tuning.dodgeStaminaCost + 1f);
            input.DodgePressed = true;
            Assert.IsFalse(Run(Step).Dodging);
        }

        [Test]
        public void OnlyACrouchedHeroInCoverIsHidden()
        {
            var spots = new List<CoverSpot>
            {
                new CoverSpot { position = new[] { 0f, 0f, 0f }, radius = 3f, concealment = 0.5f },
                new CoverSpot { position = new[] { 1f, 0f, 0f }, radius = 3f, concealment = 0.8f }
            };
            Assert.AreEqual(0f, Concealment.At(0f, 0f, false, false, spots, 0.5f));
            Assert.AreEqual(0.8f, Concealment.At(0f, 0f, true, false, spots, 0.5f), 0.001f);
            Assert.AreEqual(0.4f, Concealment.At(0f, 0f, true, true, spots, 0.5f), 0.001f);
            Assert.AreEqual(0f, Concealment.At(20f, 0f, true, false, spots, 0.5f));
        }

        [Test]
        public void EventBusDeliversByTypeAndUnsubscribes()
        {
            var bus = new EventBus();
            var sum = 0;
            void Add(int value) => sum += value;

            bus.Subscribe<int>(Add);
            bus.Publish(2);
            bus.Publish("ignored");
            bus.Unsubscribe<int>(Add);
            bus.Publish(5);
            Assert.AreEqual(2, sum);
        }
    }
}
