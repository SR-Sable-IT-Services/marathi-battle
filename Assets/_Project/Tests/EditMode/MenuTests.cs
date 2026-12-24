using GanimiKava.Content;
using GanimiKava.Meta;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    public class MenuTests
    {
        private ContentRegistry content;

        [SetUp]
        public void SetUp() => content = new TestContent().Load().Registry;

        [Test]
        public void LevelsOpenOneAfterAnother()
        {
            var levels = Campaign.Levels(content);
            Assert.AreEqual("tutorial_01", levels[0]);
            var second = levels[1];
            var save = new SaveData();
            Assert.IsTrue(Campaign.IsOpen(content, save, "tutorial_01"));
            Assert.IsFalse(Campaign.IsOpen(content, save, second));
            save.RecordClear("tutorial_01", "easy", 2);
            Assert.IsTrue(Campaign.IsOpen(content, save, second));
            Assert.IsFalse(Campaign.IsOpen(content, save, "no_such_level"));
            Assert.AreEqual(2, Campaign.BestStars(save, "tutorial_01"));
            Assert.AreEqual(0, Campaign.Stars(save, "tutorial_01", "normal"));
        }

        [Test]
        public void SettingsStepAndWrap()
        {
            Assert.AreEqual(1.2f, SettingsRules.Step(1f, 0.4f, 2f, 0.2f), 0.001f);
            Assert.AreEqual(0.4f, SettingsRules.Step(2f, 0.4f, 2f, 0.2f), 0.001f);
            Assert.AreEqual(60, SettingsRules.Next(new[] { 30, 60 }, 30));
            Assert.AreEqual(30, SettingsRules.Next(new[] { 30, 60 }, 60));
            Assert.AreEqual(30, SettingsRules.Next(new[] { 30, 60 }, 75));
        }

        [Test]
        public void DraggedControlsFollowTheFingerFromAnyCorner()
        {
            var settings = new Settings();
            foreach (var control in content.Controls.Values)
            {
                var before = SettingsRules.Placement(settings, control);
                float x = before.x, y = before.y;
                SettingsRules.Drag(settings, control, 10f, -5f, 1920f, 1080f);
                var after = settings.controlLayout[control.id];

                Assert.AreEqual(control.corner == ScreenCorner.BottomRight ? x - 10f : x + 10f, after.x, 0.01f, control.id);
                Assert.AreEqual(control.corner == ScreenCorner.TopCentre ? y - 5f : y + 5f, after.y, 0.01f, control.id);
            }
        }

        [Test]
        public void ControlsStayOnScreenAndWithinSize()
        {
            var settings = new Settings();
            var control = content.Controls["move"];
            SettingsRules.Drag(settings, control, -5000f, 5000f, 1920f, 1080f);
            Assert.AreEqual(0f, settings.controlLayout["move"].x);
            Assert.AreEqual(0f, settings.controlLayout["move"].y);

            for (var i = 0; i < 30; i++) SettingsRules.Resize(settings, control, content.Options.controlScaleStep, content.Options);
            Assert.AreEqual(content.Options.controlScaleMax, settings.controlLayout["move"].scale, 0.001f);
        }

        [Test]
        public void DefaultSettingsAreOffered()
        {
            var settings = new Settings();
            CollectionAssert.Contains(content.Options.frameRates, settings.targetFps);
            Assert.IsTrue(content.Options.graphics.Exists(g => g.id == settings.graphics));
        }
    }
}
