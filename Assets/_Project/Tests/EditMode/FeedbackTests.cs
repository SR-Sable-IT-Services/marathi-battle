using System;
using System.Linq;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    public class FeedbackTests
    {
        private FeedbackTuning feedback;

        [SetUp]
        public void SetUp() => feedback = new TestContent().Load().Registry.Feedback;

        [Test]
        public void EverySoundRendersAudiblyWithoutClipping()
        {
            foreach (var sound in feedback.sounds)
            {
                var samples = Synth.Render(sound, feedback.sampleRate);
                Assert.AreEqual((int)(sound.seconds * feedback.sampleRate), samples.Length, sound.id);
                Assert.IsTrue(samples.All(s => !float.IsNaN(s) && Math.Abs(s) <= 1f), sound.id);
                Assert.Greater(samples.Max(s => Math.Abs(s)), 0.05f, $"{sound.id} is silent");
                Assert.Less(Math.Abs(samples[samples.Length - 1]), 0.05f, $"{sound.id} ends with a click");
            }
        }

        [Test]
        public void KillCamShowsImportantAndLastFalls()
        {
            var tuning = feedback.killCam;
            Assert.IsTrue(KillCamRule.Worthy(tuning, UnitCategory.Elephant, false, 1000f));
            Assert.IsFalse(KillCamRule.Worthy(tuning, UnitCategory.Elephant, false, 1f), "too soon");
            Assert.IsFalse(KillCamRule.Worthy(tuning, UnitCategory.Infantry, false, 1000f));
            Assert.IsTrue(KillCamRule.Worthy(tuning, UnitCategory.Infantry, true, 0f));
        }

        [Test]
        public void AMissingSoundIsRejected()
        {
            var broken = new TestContent();
            broken.Replace("feedback.json", "\"id\": \"horn\"", "\"id\": \"trumpet\"");
            Assert.IsFalse(broken.Load().Success);
        }
    }
}
