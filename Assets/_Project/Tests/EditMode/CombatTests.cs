using System.Collections.Generic;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    public class CombatTests
    {
        private const float Step = 0.01f;
        private CombatTuning tuning;
        private Weapon talwar;

        [SetUp]
        public void SetUp()
        {
            var content = new TestContent().Load().Registry;
            tuning = content.Combat;
            talwar = content.Weapons["talwar"];
        }

        private static (int swings, int hits) Run(MeleeCombo combo, float seconds, bool mash)
        {
            int swings = 0, hits = 0;
            for (var t = 0f; t < seconds; t += Step)
            {
                if (mash && combo.Swinging) combo.Press();
                var tick = combo.Tick(Step);
                if (tick.Started) swings++;
                if (tick.Hit) hits++;
            }
            return (swings, hits);
        }

        [Test]
        public void OnePressSwingsAndHitsOnce()
        {
            var combo = new MeleeCombo(talwar, tuning, _ => true);
            combo.Press();
            Assert.AreEqual((1, 1), Run(combo, 3f, false));
        }

        [Test]
        public void PressingThroughChainsTheWholeComboThenRests()
        {
            var combo = new MeleeCombo(talwar, tuning, _ => true);
            combo.Press();
            Assert.AreEqual((talwar.comboHits, talwar.comboHits), Run(combo, talwar.cooldown * talwar.comboHits + 0.1f, true));
            combo.Press();
            Assert.IsFalse(combo.Swinging, "swung during the finisher's recovery");
            Run(combo, tuning.finisherRecoverySeconds, false);
            combo.Press();
            Assert.IsTrue(combo.Swinging);
            Assert.AreEqual(1f, combo.DamageScale, 0.001f);
        }

        [Test]
        public void AQuickSecondPressContinuesAndALatePressStartsOver()
        {
            var combo = new MeleeCombo(talwar, tuning, _ => true);
            combo.Press();
            Run(combo, talwar.cooldown + 0.05f, false);
            combo.Press();
            Assert.AreEqual(1f + tuning.comboDamageStep, combo.DamageScale, 0.001f);

            Run(combo, talwar.cooldown + tuning.comboWindowSeconds + 0.1f, false);
            combo.Press();
            Assert.AreEqual(1f, combo.DamageScale, 0.001f);
        }

        [Test]
        public void NoStaminaNoSwing()
        {
            var combo = new MeleeCombo(talwar, tuning, _ => false);
            combo.Press();
            Assert.IsFalse(combo.Swinging);
        }

        [Test]
        public void DamageStunBuffsAndDeath()
        {
            var fighter = new Fighter(100f);
            Assert.AreEqual(30f, fighter.Hit(30f, 0.5f));
            Assert.IsTrue(fighter.Stunned);
            fighter.Tick(1f);
            Assert.IsFalse(fighter.Stunned);

            fighter.Guard(0.5f, 5f);
            Assert.AreEqual(10f, fighter.Hit(20f, 0.5f));
            Assert.IsFalse(fighter.Stunned);
            fighter.Rally(1.25f, 2f);
            Assert.AreEqual(1.25f, fighter.DamageMultiplier);
            fighter.Tick(6f);
            Assert.AreEqual(1f, fighter.DamageMultiplier);

            Assert.AreEqual(60f, fighter.Hit(500f, 0f));
            Assert.IsFalse(fighter.Alive);
            Assert.AreEqual(0f, fighter.Hit(5f, 0f));
            fighter.Revive();
            Assert.AreEqual(100f, fighter.Health);
        }

        [Test]
        public void MeleeArcAndReach()
        {
            var origin = new Vec3(0, 0, 0);
            var ahead = new Vec3(0, 0, 1);
            Assert.IsTrue(Aim.InArc(origin, ahead, new Vec3(0.5f, 0, 1.5f), 2f, 120f));
            Assert.IsFalse(Aim.InArc(origin, ahead, new Vec3(0, 0, -1), 2f, 120f), "hit behind");
            Assert.IsFalse(Aim.InArc(origin, ahead, new Vec3(0, 0, 3), 2f, 120f), "hit out of reach");
        }

        [Test]
        public void AimAssistBendsOnlyTowardNearbyTargets()
        {
            var origin = new Vec3(0, 0, 0);
            var ahead = new Vec3(0, 0, 1);
            var targets = new List<Vec3> { new Vec3(1, 0, 10), new Vec3(10, 0, 1) };

            Assert.AreEqual(0f, Aim.Assist(origin, ahead, targets, 0f, 14f, 40f).X, 0.0001f);
            var half = Aim.Assist(origin, ahead, targets, 0.5f, 14f, 40f);
            var full = Aim.Assist(origin, ahead, targets, 1f, 14f, 40f);
            Assert.Greater(half.X, 0f);
            Assert.Greater(full.X, half.X);
            Assert.AreEqual(0f, Vec3.Angle(full, targets[0]), 0.1f);
            Assert.AreEqual(0f, Aim.Assist(origin, ahead, targets, 1f, 14f, 5f).X, 0.0001f);
        }

        [Test]
        public void CooldownAndPool()
        {
            var cooldown = new Cooldown(2f);
            Assert.IsTrue(cooldown.TryUse());
            Assert.IsFalse(cooldown.TryUse());
            cooldown.Tick(2f);
            Assert.IsTrue(cooldown.TryUse());

            var made = 0;
            var pool = new Pool<object>(() => { made++; return new object(); });
            var first = pool.Get();
            pool.Return(first);
            pool.Return(first);
            Assert.AreSame(first, pool.Get());
            Assert.AreNotSame(first, pool.Get());
            Assert.AreEqual(2, made);
        }

        [Test]
        public void AbilityWithoutItsNumbersIsRejected()
        {
            var content = new TestContent();
            content.Replace("abilities.json", "\"radius\"", "\"range\"");
            Assert.IsFalse(content.Load().Success);
        }
    }
}
