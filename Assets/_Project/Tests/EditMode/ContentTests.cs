using System.Linq;
using GanimiKava.Content;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    public class ContentTests
    {
        private const string Level = "levels/tutorial_01.json";

        private static void AssertRejected(TestContent content, string expected)
        {
            var result = content.Load();
            Assert.IsFalse(result.Success, "content was accepted");
            Assert.IsNull(result.Registry);
            Assert.IsTrue(result.Errors.Any(e => e.Contains(expected)),
                $"no error containing '{expected}':\n{string.Join("\n", result.Errors)}");
        }

        [Test]
        public void ShippedContentIsValid()
        {
            var result = new TestContent().Load();
            Assert.IsTrue(result.Success, string.Join("\n", result.Errors));
            Assert.AreEqual(3, result.Registry.Difficulties.Count);
            Assert.IsTrue(result.Registry.Levels.ContainsKey("tutorial_01"));
        }

        [Test]
        public void MarathiIsDefaultAndWrittenInDevanagari()
        {
            var registry = new TestContent().Load().Registry;
            Assert.AreEqual("तलवार", registry.Text("weapon.talwar.name"));
            Assert.AreEqual("Talwar", registry.Text("weapon.talwar.name", ContentRegistry.English));
            foreach (var text in registry.Texts.Values)
                Assert.IsTrue(text.mr.Any(c => c >= '\u0900' && c <= '\u097F'), text.id);
        }

        [TestCase("\"weaponIds\": [\"talwar\"", "\"weaponIds\": [\"nope\"", "unknown weapon 'nope'")]
        [TestCase("\"health\": 220", "\"health\": -5", "stats.health")]
        [TestCase("\"health\": 220", "\"helth\": 220", "helth")]
        [TestCase("\"health\": 220, ", "", "health")]
        [TestCase("\"role\": \"hero\"", "\"role\": \"wizard\"", "role")]
        [TestCase("\"role\": \"hero\"", "\"role\": 0", "role")]
        [TestCase("unit.tanaji.name", "unit.missing.name", "missing text")]
        [TestCase("\"id\": \"baji_prabhu\"", "\"id\": \"tanaji\"", "duplicate id 'tanaji'")]
        public void BrokenUnitsAreRejected(string find, string replacement, string expected)
        {
            var content = new TestContent();
            content.Replace("units.json", find, replacement);
            AssertRejected(content, expected);
        }

        [TestCase("\"pathId\": \"pass_road\"", "\"pathId\": \"nowhere\"", "unknown path")]
        [TestCase("\"unitId\": \"enemy_scout\"", "\"unitId\": \"tanaji\"", "is not a Enemy")]
        [TestCase("\"chapterId\": \"tutorial\"", "\"chapterId\": \"maval\"", "not listed in chapter")]
        [TestCase("\"reinforcementSeconds\": 120", "\"reinforcementSeconds\": 0", "reinforcementSeconds")]
        public void BrokenLevelsAreRejected(string find, string replacement, string expected)
        {
            var content = new TestContent();
            content.Replace(Level, find, replacement);
            AssertRejected(content, expected);
        }

        [Test]
        public void EveryTrapNeedsASpot()
        {
            var content = new TestContent();
            content.Replace("levels/tutorial_01.json", "\"trapIds\": [", "\"trapIds\": [\"rope_bridge\",");
            AssertRejected(content, "no trap spot");
        }

        [Test]
        public void HoldThePassNeedsAHoldTime()
        {
            var content = new TestContent();
            content.Replace("levels/tutorial_01.json", "\"mode\": \"ambush\"", "\"mode\": \"holdPass\"");
            AssertRejected(content, "holdSeconds");
        }

        [Test]
        public void AByteOrderMarkIsAccepted()
        {
            var content = new TestContent();
            content.Set("units.json", "\uFEFF" + content.Read("units.json"));
            Assert.IsTrue(content.Load().Success);
        }

        [Test]
        public void EmptyMarathiTextIsRejected()
        {
            var content = new TestContent();
            content.Replace("strings/content.json", "\"mr\": \"सोपे\"", "\"mr\": \"\"");
            AssertRejected(content, "mr is empty");
        }

        [Test]
        public void NewerSchemaIsRejected()
        {
            var content = new TestContent();
            content.Replace("manifest.json", "\"schemaVersion\": 1", "\"schemaVersion\": 99");
            AssertRejected(content, "schemaVersion 99");
        }

        [Test]
        public void MissingAndMalformedFilesAreReportedByName()
        {
            var missing = new TestContent();
            missing.Replace("manifest.json", "weapons.json", "gone.json");
            AssertRejected(missing, "gone.json");

            var malformed = new TestContent();
            malformed.Set("traps.json", "{ not json");
            AssertRejected(malformed, "traps.json");
        }

        [Test]
        public void PathsCannotLeaveTheContentFolder()
        {
            var content = new TestContent();
            content.Replace("manifest.json", "weapons.json", "../weapons.json");
            AssertRejected(content, "unsafe path");
        }
    }
}

namespace GanimiKava.Tests
{
    public class AssetKeyTests
    {
        [Test]
        public void EveryKindOfAssetIsCollectedOnce()
        {
            var keys = AssetKeys.Collect(new TestContent().Load().Registry);
            Assert.AreEqual(keys.Count, keys.Select(k => k.Key).Distinct().Count());
            foreach (AssetKind kind in System.Enum.GetValues(typeof(AssetKind)))
                Assert.IsTrue(keys.Any(k => k.Kind == kind), kind.ToString());
        }

        [TestCase("\"assetKey\": \"units/tanaji\"", "\"assetKey\": \"../tanaji\"", "folder/name")]
        [TestCase("\"assetKey\": \"units/tanaji\"", "\"assetKey\": \"weapons/talwar\"", "two different kinds")]
        public void BadAssetKeysAreRejected(string find, string replacement, string expected)
        {
            var content = new TestContent();
            content.Replace("units.json", find, replacement);
            var result = content.Load();
            Assert.IsTrue(result.Errors.Any(e => e.Contains(expected)), string.Join("\n", result.Errors));
        }
    }
}
