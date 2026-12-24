using System;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    public class FigureTests
    {
        private FigureTuning tuning;

        [SetUp]
        public void SetUp() => tuning = new TestContent().Load().Registry.Animation.figure;

        private FigurePose Pose(float phase = 0f, float moving = 0f, float crouch = 0f,
            FigureAction action = FigureAction.None, float progress = 0f, float fallen = 0f) =>
            FigurePose.At(tuning, phase, moving, crouch, action, progress, fallen);

        [Test]
        public void LegsSwingOppositeWaysOnlyWhenMoving()
        {
            Assert.AreEqual(0f, Pose(0.25f).LeftLeg, 0.01f);
            var walking = Pose(0.25f, 1f);
            Assert.AreEqual(tuning.legSwingDegrees, walking.LeftLeg, 0.01f);
            Assert.AreEqual(-walking.LeftLeg, walking.RightLeg, 0.01f);
        }

        [Test]
        public void ASlashWindsUpThenCrosses()
        {
            var back = Pose(action: FigureAction.Slash, progress: 0.3f).RightArmSide;
            var through = Pose(action: FigureAction.Slash, progress: 0.7f).RightArmSide;
            Assert.Greater(back, 0f);
            Assert.Less(through, 0f);
            Assert.AreEqual(0f, Pose(action: FigureAction.Slash, progress: 1f).RightArmSide, 0.01f);
        }

        [Test]
        public void EveryActionStaysWithinReason()
        {
            foreach (FigureAction action in Enum.GetValues(typeof(FigureAction)))
                for (var t = 0f; t <= 1f; t += 0.05f)
                {
                    var pose = Pose(0.3f, 1f, 1f, action, t);
                    foreach (var angle in new[] { pose.LeftLeg, pose.RightLeg, pose.LeftArm, pose.RightArm, pose.RightArmSide, pose.Lean })
                        Assert.LessOrEqual(Math.Abs(angle), 200f, action.ToString());
                }
        }

        [Test]
        public void FallingLaysTheFigureDown() => Assert.AreEqual(90f, Pose(fallen: 1f).Fall);
    }
}

namespace GanimiKava.Tests
{
    public class ValleyTests
    {
        [Test]
        public void HillsStayClearOfEverythingInEveryLevel()
        {
            var content = new TestContent().Load().Registry;
            foreach (var level in content.Levels.Values)
            {
                var valley = Valley.Around(level, content.Scenery.valleyMarginMetres);
                foreach (var path in level.paths)
                foreach (var point in path.points)
                    Assert.IsTrue(point[0] > valley.West && point[0] < valley.East && point[2] > valley.South && point[2] < valley.North, level.id);
                Assert.Less(Math.Max(valley.East, -valley.West), 95f, level.id);
                Assert.Less(Math.Max(valley.North, -valley.South), 95f, level.id);
            }
        }
    }
}

namespace GanimiKava.Tests
{
    public class SquadOrderTests
    {
        [Test]
        public void AnOrderGoesToTheChosenSquadOnly()
        {
            var orders = new SquadOrders();
            orders.Add();
            orders.Add();
            orders.SelectNext();
            orders.Give(SquadOrder.Flank);
            Assert.AreEqual(SquadOrder.Flank, orders.Of(0));
            Assert.AreEqual(SquadOrder.Hold, orders.Of(1));
            orders.SelectNext();
            orders.SelectNext();
            Assert.AreEqual(-1, orders.Selected);
            orders.Give(SquadOrder.Retreat);
            Assert.IsTrue(orders.AllRetreating);
        }

        [Test]
        public void OneSquadLeavingDoesNotEndTheFight()
        {
            var orders = new SquadOrders();
            orders.Add();
            orders.Add();
            orders.SelectNext();
            orders.Give(SquadOrder.Retreat);
            Assert.IsFalse(orders.AllRetreating);
            orders.Replace(SquadOrder.Hold, SquadOrder.Attack);
            Assert.AreEqual(SquadOrder.Retreat, orders.Of(0));
            Assert.AreEqual(SquadOrder.Attack, orders.Of(1));
        }

        [Test]
        public void WithoutSquadsTheHeroCanStillWithdraw()
        {
            var orders = new SquadOrders();
            orders.Give(SquadOrder.Retreat);
            Assert.IsTrue(orders.AllRetreating);
        }
    }
}
