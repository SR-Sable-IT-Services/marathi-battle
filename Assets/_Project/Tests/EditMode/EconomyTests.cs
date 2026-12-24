using System;
using System.Linq;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using GanimiKava.Meta;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    public class EconomyTests
    {
        private ContentRegistry content;
        private SaveData save;

        [SetUp]
        public void SetUp()
        {
            content = new TestContent().Load().Registry;
            save = new SaveData();
        }

        private LevelReport Win(string level = "tutorial_01") => new LevelReport
        {
            levelId = level, difficultyId = "normal", won = true, stars = 2, hons = 100, xp = 200
        };

        [Test]
        public void RanksFollowXp()
        {
            Assert.AreEqual("mavla", Progression.RankFor(content, 0).id);
            Assert.AreEqual("naik", Progression.RankFor(content, 150).id);
            Assert.AreEqual("hawaldar", Progression.NextRank(content, 150).id);
            Assert.IsNull(Progression.NextRank(content, 1000000));
        }

        [Test]
        public void RankUnitsStayLockedUntilTheRank()
        {
            var cavalry = content.Units["light_cavalry"];
            Assert.IsFalse(Progression.IsUnlocked(content, save, cavalry));
            save.xp = 1000;
            Assert.IsTrue(Progression.IsUnlocked(content, save, cavalry));
        }

        [Test]
        public void EveryLevelHasAHeroAndASquadForANewPlayer()
        {
            foreach (var level in content.Levels.Values)
            {
                var first = content.Units[level.heroIds[0]];
                Assert.IsTrue(level.squadIds.Any(id => Progression.IsUnlocked(content, save, content.Units[id])), level.id);
                // The story hero is played even while locked elsewhere.
                Assert.AreEqual(UnitRole.Hero, first.role, level.id);
            }
        }

        [Test]
        public void UpgradesCostHonsAndStrengthen()
        {
            var tanaji = content.Units["tanaji"];
            Assert.AreEqual(PurchaseResult.NotEnoughHons, Progression.BuyUpgrade(content, save, "tanaji"));
            save.hons = 10000;
            var cost = 0;
            while (Progression.NextUpgrade(content, save, "tanaji") != null)
            {
                cost += Progression.NextUpgrade(content, save, "tanaji").costHons;
                Assert.AreEqual(PurchaseResult.Ok, Progression.BuyUpgrade(content, save, "tanaji"));
            }
            Assert.AreEqual(10000 - cost, save.hons);
            Assert.AreEqual(PurchaseResult.Maxed, Progression.BuyUpgrade(content, save, "tanaji"));

            var upgraded = Progression.Upgraded(content, save, tanaji);
            Assert.Greater(upgraded.stats.health, tanaji.stats.health);
            Assert.AreEqual(220f, tanaji.stats.health, "the content itself must not change");

            Assert.AreEqual(PurchaseResult.Locked, Progression.BuyUpgrade(content, save, "light_cavalry"));
            Assert.AreEqual(PurchaseResult.Maxed, Progression.BuyUpgrade(content, save, "smoke"));
            Assert.AreEqual(PurchaseResult.Ok, Progression.BuyUpgrade(content, save, "rockslide"));
            Assert.Greater(Progression.Upgraded(content, save, content.Traps["rockslide"]).damage, content.Traps["rockslide"].damage);
        }

        [Test]
        public void ASaveWithTooHighALevelIsClamped()
        {
            save.upgrades["tanaji"] = 99;
            Assert.AreEqual(3, Progression.Level(content, save, "tanaji"));
        }

        [Test]
        public void AWinPaysOnceAndAchievementsPayOnlyOnce()
        {
            var first = Rewards.Apply(content, save, Win());
            Assert.AreEqual(150, first.hons, "reward plus first victory");
            Assert.AreEqual("naik", first.newRank.id);
            Assert.IsTrue(save.IsCleared("tutorial_01", "normal"));

            var second = Rewards.Apply(content, save, Win());
            Assert.AreEqual(100, second.hons);
            Assert.IsEmpty(second.achievements);
            Assert.AreEqual(250, save.hons);
        }

        [Test]
        public void ALossPaysNothingButCountsTraps()
        {
            var report = Win();
            report.won = false;
            report.trapsUsed = 3;
            var gains = Rewards.Apply(content, save, report);
            Assert.AreEqual(0, gains.hons + gains.xp);
            Assert.IsFalse(save.IsCleared("tutorial_01", "normal"));
            Assert.AreEqual(3, save.achievementProgress["trap_master"]);
        }

        [Test]
        public void DailyIsTheSameAllDayAndStreaksBuild()
        {
            var a = Daily.For(content, save, "2026-03-05");
            var b = Daily.For(content, save, "2026-03-05");
            Assert.AreEqual(a.levelId + a.conditionId + a.enemyMultiplier, b.levelId + b.conditionId + b.enemyMultiplier);
            Assert.AreEqual("tutorial_01", a.levelId, "only opened levels");

            var rules = content.Daily;
            Assert.AreEqual(rules.rewardHons + rules.streakBonusHons[0], Daily.Complete(rules, save, "2026-03-05"));
            Assert.AreEqual(0, Daily.Complete(rules, save, "2026-03-05"), "paid twice");
            Assert.AreEqual(0, Daily.Complete(rules, save, "2026-03-01"), "clock turned back");
            Assert.AreEqual(rules.rewardHons + rules.streakBonusHons[1], Daily.Complete(rules, save, "2026-03-06"));
            Assert.AreEqual(2, Daily.Streak(save, "2026-03-07"));
            Assert.AreEqual(0, Daily.Streak(save, "2026-03-08"), "a day was missed");
        }

        [Test]
        public void ADailyWinOpensNothing()
        {
            var report = Win();
            report.dailyDate = "2026-03-05";
            var gains = Rewards.Apply(content, save, report);
            Assert.Greater(gains.dailyHons, 0);
            Assert.IsFalse(save.IsCleared("tutorial_01", "normal"));
        }

        // A sanity check on the numbers, not proof that they feel right.
        [Test]
        public void TheCampaignEarnsEnoughToMatter()
        {
            var normal = content.Difficulties["normal"];
            var total = 0;
            var xp = 0;
            foreach (var level in content.Levels.Values)
            {
                var reward = LevelScore.Rewards(level, content.Economy, normal, 2, 0);
                total += reward.hons;
                xp += reward.xp;
            }
            Func<string, int> fullCost = curve => content.UpgradeCurves[curve].levels.Sum(l => l.costHons);
            Assert.Greater(total, fullCost("hero") + fullCost("squad"), "a hero and a squad can be maxed");
            Assert.Less(total, fullCost("hero") * 2 + fullCost("squad") * 4 + fullCost("trap") * 4, "not everything at once");
            Assert.GreaterOrEqual(xp, content.Ranks["jumledar"].xpRequired, "cavalry opens during the campaign");
        }
    }
}
