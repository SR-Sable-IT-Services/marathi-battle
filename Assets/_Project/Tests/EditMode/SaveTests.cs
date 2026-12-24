using System;
using System.Collections.Generic;
using System.IO;
using GanimiKava.Meta;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace GanimiKava.Tests
{
    public class SaveTests
    {
        private string folder;

        [SetUp]
        public void SetUp() => folder = Path.Combine(Path.GetTempPath(), "gk_" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        private SaveManager Open(int version = SaveData.CurrentVersion, Dictionary<int, Action<JObject>> migrations = null) =>
            new SaveManager(new FileSaveStorage(folder), 100, migrations, version);

        private string MainFile => Path.Combine(folder, "save.json");

        [Test]
        public void FirstRunStartsWithStartingHonsInMarathi()
        {
            var save = Open();
            Assert.AreEqual(SaveLoadStatus.New, save.Load());
            Assert.AreEqual(100, save.Data.hons);
            Assert.AreEqual("mr", save.Data.settings.language);
        }

        [Test]
        public void ProgressSurvivesAReloadAndKeepsBestStars()
        {
            var save = Open();
            save.Load();
            save.Data.RecordClear("tutorial_01", "normal", 3);
            save.Data.RecordClear("tutorial_01", "normal", 1);
            save.Data.upgrades["from_a_future_server"] = 2;
            save.Save();

            var again = Open();
            Assert.AreEqual(SaveLoadStatus.Loaded, again.Load());
            Assert.AreEqual(3, again.Data.levels["tutorial_01"]["normal"].stars);
            Assert.AreEqual(2, again.Data.upgrades["from_a_future_server"]);
        }

        [Test]
        public void HardOpensOnlyAfterNormalIsCleared()
        {
            var data = new SaveData();
            Assert.IsFalse(data.IsDifficultyUnlocked("a", "normal"));
            data.RecordClear("a", "easy", 3);
            Assert.IsFalse(data.IsDifficultyUnlocked("a", "normal"));
            data.RecordClear("a", "normal", 1);
            Assert.IsTrue(data.IsDifficultyUnlocked("a", "normal"));
        }

        [Test]
        public void OldSavesAreMigratedStepByStep()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(MainFile, "{\"version\":1,\"coins\":7}");
            var migrations = new Dictionary<int, Action<JObject>>
            {
                { 1, root => { root["gold"] = root["coins"]; root.Remove("coins"); } },
                { 2, root => { root["hons"] = root["gold"]; root.Remove("gold"); } }
            };

            var save = Open(3, migrations);
            Assert.AreEqual(SaveLoadStatus.Loaded, save.Load());
            Assert.AreEqual(7, save.Data.hons);
            Assert.AreEqual(3, save.Data.version);
        }

        [Test]
        public void ASaveFromANewerAppIsLeftUntouched()
        {
            Directory.CreateDirectory(folder);
            const string future = "{\"version\":50,\"hons\":9}";
            File.WriteAllText(MainFile, future);

            var save = Open();
            Assert.AreEqual(SaveLoadStatus.FromNewerApp, save.Load());
            save.Save();
            Assert.AreEqual(future, File.ReadAllText(MainFile));
        }

        [Test]
        public void ACorruptSaveFallsBackToTheBackup()
        {
            var save = Open();
            save.Load();
            save.Data.hons = 500;
            save.Save();
            save.Save();
            File.WriteAllText(MainFile, "{ broken");

            var again = Open();
            Assert.AreEqual(SaveLoadStatus.RecoveredFromBackup, again.Load());
            Assert.AreEqual(500, again.Data.hons);
            again.Save();
            StringAssert.Contains("500", File.ReadAllText(MainFile + ".bak"));
            Assert.IsTrue(File.Exists(MainFile + ".corrupt"));
        }

        [Test]
        public void ACorruptSaveWithNoBackupResets()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(MainFile, "garbage");

            var save = Open();
            Assert.AreEqual(SaveLoadStatus.Reset, save.Load());
            Assert.AreEqual(100, save.Data.hons);
            Assert.IsTrue(File.Exists(MainFile + ".corrupt"));
        }
    }
}
