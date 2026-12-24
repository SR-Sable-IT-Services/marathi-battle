using System;
using System.Collections.Generic;
using System.Linq;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using GanimiKava.Meta;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    /// <summary>Checks on every level's layout and numbers that the schema cannot make.
    /// They do not replace playing the levels.</summary>
    public class LevelTests
    {
        private ContentRegistry content;

        [SetUp]
        public void SetUp() => content = new TestContent().Load().Registry;

        [Test]
        public void TheCampaignIsATutorialAndThreeChaptersOfFive()
        {
            var chapters = Campaign.Chapters(content);
            CollectionAssert.AreEqual(new[] { 1, 5, 5, 5 }, chapters.Select(c => c.levelIds.Count).ToArray());
            Assert.AreEqual(content.Levels.Count, Campaign.Levels(content).Distinct().Count());
        }

        [Test]
        public void EveryBudgetBuysASquadAndATrap()
        {
            Each((level, problems) =>
            {
                var cheapest = level.squadIds.Min(id => content.Units[id].planCost)
                               + level.trapIds.Min(id => content.Traps[id].planCost);
                foreach (var difficulty in content.Difficulties.Values)
                    if (DifficultyScaler.PlanBudget(level.planBudget, difficulty) < cheapest)
                        problems.Add($"budget too small on {difficulty.id}");
            });
        }

        [Test]
        public void TheHeroStartsOutOfSight()
        {
            var sight = content.Units.Values.Where(u => u.perception != null).Max(u => u.perception.visionRange)
                        * content.Difficulties.Values.Max(d => d.visionRangeMultiplier);
            Each((level, problems) =>
            {
                foreach (var wave in level.waves)
                    if (Flat(level.heroSpawn.position, Path(level, wave.pathId).points[0]) < sight)
                        problems.Add("an enemy can see the start");
            });
        }

        [Test]
        public void EscapeIsAwayFromTheRoadAndCoverIsOffIt()
        {
            Each((level, problems) =>
            {
                foreach (var zone in level.escapeZones)
                    if (ToPaths(level, zone.position) < zone.radius + 10f) problems.Add("escape zone too near a path");
                foreach (var spot in level.coverSpots)
                    if (ToPaths(level, spot.position) < spot.radius) problems.Add($"{spot.id} sits on a path");
            });
        }

        [Test]
        public void TrapsReachThePath()
        {
            Each((level, problems) =>
            {
                foreach (var spot in level.trapSpots)
                    if (ToPaths(level, spot.position) > 4f) problems.Add($"{spot.id} is away from every path");
            });
        }

        [Test]
        public void EverythingIsOnTheGround()
        {
            Each((level, problems) =>
            {
                var points = level.paths.SelectMany(p => p.points)
                    .Concat(level.coverSpots.Select(s => s.position))
                    .Concat(level.escapeZones.Select(z => z.position))
                    .Append(level.heroSpawn.position);
                if (points.Any(p => Math.Abs(p[0]) > 90f || Math.Abs(p[2]) > 90f)) problems.Add("outside the ground");
            });
        }

        [Test]
        public void APassIsHeldUntilTheLastGroupHasCome()
        {
            Each((level, problems) =>
            {
                if (level.mode != LevelMode.HoldPass) return;
                var spread = level.waves.Max(w => w.delaySeconds) - level.waves.Min(w => w.delaySeconds);
                if (level.holdSeconds <= spread + 20f) problems.Add("won before the last group arrives");
            });
        }

        [Test]
        public void TutorialHintsAdvanceInOrder()
        {
            var guide = new TutorialGuide(content.Levels["tutorial_01"].tutorial);
            Assert.AreEqual("scout", guide.Current.id);
            Assert.IsNull(guide.Notify(TutorialTrigger.Attacked), "a later action must not skip hints");
            Assert.AreEqual("scout", guide.Notify(TutorialTrigger.PlanOpened).id);
            Assert.AreEqual("place", guide.Notify(TutorialTrigger.UnitPlaced).id);
            Assert.AreEqual("begin", guide.Notify(TutorialTrigger.Began).id);
            Assert.AreEqual("horn", guide.Notify(TutorialTrigger.AmbushSprung).id, "springing early skips walking hints");
            Assert.AreEqual("escape", guide.Notify(TutorialTrigger.Won).id);
            Assert.IsNull(guide.Current);
        }

        private void Each(Action<Level, List<string>> check)
        {
            var failures = new List<string>();
            foreach (var level in content.Levels.Values)
            {
                var problems = new List<string>();
                check(level, problems);
                failures.AddRange(problems.Select(p => $"{level.id}: {p}"));
            }
            CollectionAssert.IsEmpty(failures);
        }

        private static EnemyPath Path(Level level, string id) => level.paths.First(p => p.id == id);

        private static float Flat(float[] a, float[] b) => new Vec3(a[0] - b[0], 0f, a[2] - b[2]).Length;

        private static float ToPaths(Level level, float[] point)
        {
            var nearest = float.MaxValue;
            foreach (var path in level.paths)
            {
                var segments = path.loop ? path.points.Count : path.points.Count - 1;
                for (var i = 0; i < segments; i++)
                {
                    var a = path.points[i];
                    var b = path.points[(i + 1) % path.points.Count];
                    float dx = b[0] - a[0], dz = b[2] - a[2];
                    var t = Math.Max(0f, Math.Min(1f, ((point[0] - a[0]) * dx + (point[2] - a[2]) * dz) / (dx * dx + dz * dz)));
                    nearest = Math.Min(nearest, Flat(point, new[] { a[0] + dx * t, 0f, a[2] + dz * t }));
                }
            }
            return nearest;
        }
    }
}
