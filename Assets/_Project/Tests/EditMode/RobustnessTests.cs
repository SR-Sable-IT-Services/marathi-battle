using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using GanimiKava.Meta;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    /// <summary>Damages every value in turn. Bad data must produce errors, never a crash.</summary>
    public class RobustnessTests
    {
        private static readonly JToken[] Junk =
        {
            JValue.CreateNull(), new JValue("junk"), new JValue(-1), new JValue(1e30), new JValue(true),
            new JArray(), new JArray(JValue.CreateNull()), new JObject()
        };

        /// <summary>Every document with one value removed or replaced.</summary>
        private static IEnumerable<(string what, string json)> Damaged(string original)
        {
            var paths = JObject.Parse(original).Descendants().Where(t => !(t is JProperty)).Select(t => t.Path).ToList();
            foreach (var path in paths)
            {
                foreach (var junk in Junk)
                {
                    var root = JObject.Parse(original);
                    root.SelectToken(path).Replace(junk.DeepClone());
                    yield return ($"{path} = {junk.ToString(Formatting.None)}", root.ToString());
                }

                var removed = JObject.Parse(original);
                var target = removed.SelectToken(path);
                if (target.Parent is JProperty property) property.Remove();
                else target.Remove();
                yield return ($"{path} removed", removed.ToString());
            }
        }

        [Test]
        public void DamagedContentNeverThrows()
        {
            var clean = new TestContent();
            var manifest = JObject.Parse(clean.Read("manifest.json"));
            var files = manifest["files"].Select(f => (string)f["path"]).Prepend("manifest.json");
            var failures = new List<string>();

            foreach (var file in files)
            {
                // Long lists repeat the same shape, so their first items are enough.
                var document = JObject.Parse(clean.Read(file));
                if (file.StartsWith("strings") && document["items"] is JArray texts)
                    while (texts.Count > 3) texts.RemoveAt(texts.Count - 1);

                foreach (var (what, json) in Damaged(document.ToString()))
                {
                    var content = new TestContent();
                    content.Set(file, json);
                    try { content.Load(); }
                    catch (Exception e) { failures.Add($"{file}: {what}: {e.GetType().Name}"); }
                }
            }

            Assert.IsEmpty(failures, $"{failures.Count} crashes:\n{string.Join("\n", failures.Take(40))}");
        }

        [Test]
        public void DamagedSavesNeverThrowOrLeaveHoles()
        {
            var full = new SaveData { hons = 5 };
            full.RecordClear("tutorial_01", "normal", 2);
            full.upgrades["tanaji"] = 1;
            full.unlockedUnits.Add("tanaji");
            full.settings.controlLayout["attack"] = new ControlPlacement { x = 1, y = 2 };
            var failures = new List<string>();

            foreach (var (what, json) in Damaged(JsonConvert.SerializeObject(full)))
            {
                try
                {
                    var save = new SaveManager(new MemoryStorage(json), 100);
                    save.Load();
                    var d = save.Data;
                    d.RecordClear("tutorial_01", "normal", 1);
                    d.IsCleared("x", "normal");
                    foreach (var byDifficulty in d.levels.Values)
                        foreach (var record in byDifficulty.Values) Assert.IsNotNull(record);
                    foreach (var placement in d.settings.controlLayout.Values) Assert.IsNotNull(placement);
                    d.upgrades["a"] = 1;
                    d.badges.Add("a");
                    d.unlockedUnits.Add("a");
                    d.achievementProgress["a"] = 1;
                    Assert.IsNotNull(d.daily.lastDate);
                    Assert.IsNotNull(d.settings.language);
                    Assert.IsNotNull(d.settings.graphics);
                }
                catch (Exception e) { failures.Add($"{what}: {e.GetType().Name}"); }
            }

            Assert.IsEmpty(failures, $"{failures.Count} failures:\n{string.Join("\n", failures.Take(40))}");
        }

        [TestCase("mr-IN")]
        [TestCase("de-DE")]
        [TestCase("tr-TR")]
        public void PhoneLanguageDoesNotChangeParsing(string culture)
        {
            var before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);
                var result = new TestContent().Load();
                Assert.IsTrue(result.Success, string.Join("\n", result.Errors));
                Assert.AreEqual(0.6f, result.Registry.Weapons["talwar"].cooldown, 0.0001f);
            }
            finally { Thread.CurrentThread.CurrentCulture = before; }
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            private string main;
            public MemoryStorage(string json) { main = json; }
            public string ReadMain() => main;
            public string ReadBackup() => null;
            public void Write(string json) => main = json;
            public void SetAsideMain() => main = null;
        }
    }
}
