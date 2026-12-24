using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GanimiKava.Meta
{
    public enum SaveLoadStatus { New, Loaded, RecoveredFromBackup, Reset, FromNewerApp }

    public sealed class SaveManager
    {
        private readonly ISaveStorage storage;
        private readonly int startingHons;
        private readonly IReadOnlyDictionary<int, Action<JObject>> migrations;
        private readonly int currentVersion;

        public SaveData Data { get; private set; }
        /// <summary>True when the file is from a newer app version and must not be overwritten.</summary>
        public bool ReadOnly { get; private set; }

        /// <param name="migrations">Key n upgrades a version n save to n + 1. Add one with every format change.</param>
        public SaveManager(ISaveStorage storage, int startingHons,
            IReadOnlyDictionary<int, Action<JObject>> migrations = null, int currentVersion = SaveData.CurrentVersion)
        {
            this.storage = storage;
            this.startingHons = startingHons;
            this.migrations = migrations ?? new Dictionary<int, Action<JObject>>();
            this.currentVersion = currentVersion;
        }

        public SaveLoadStatus Load()
        {
            ReadOnly = false;
            var main = storage.ReadMain();
            var status = Parse(main, out var data);

            if (status == SaveLoadStatus.FromNewerApp)
            {
                ReadOnly = true;
                Data = Fresh();
                return status;
            }

            if (data == null)
            {
                if (main != null) storage.SetAsideMain();

                var backupStatus = Parse(storage.ReadBackup(), out data);
                if (backupStatus == SaveLoadStatus.FromNewerApp)
                {
                    ReadOnly = true;
                    Data = Fresh();
                    return backupStatus;
                }

                if (data != null) status = SaveLoadStatus.RecoveredFromBackup;
                else status = main == null ? SaveLoadStatus.New : SaveLoadStatus.Reset;
            }

            Data = data ?? Fresh();
            return status;
        }

        public void Save()
        {
            if (Data == null) throw new InvalidOperationException("Call Load first.");
            if (ReadOnly) return;
            Data.version = currentVersion;
            storage.Write(JsonConvert.SerializeObject(Data, Formatting.Indented));
        }

        /// <summary>A null in the file would replace a default with a hole.</summary>
        private static void RemoveNulls(JToken token)
        {
            foreach (var child in token.Children().ToList())
            {
                var value = child is JProperty property ? property.Value : child;
                if (value.Type == JTokenType.Null) child.Remove();
                else RemoveNulls(value);
            }
        }

        private SaveData Fresh() => new SaveData { version = currentVersion, hons = startingHons };

        private SaveLoadStatus Parse(string json, out SaveData data)
        {
            data = null;
            if (json == null) return SaveLoadStatus.New;

            try
            {
                var root = JObject.Parse(json);
                var version = root.Value<int?>("version") ?? 0;
                if (version > currentVersion) return SaveLoadStatus.FromNewerApp;
                if (version < 1) return SaveLoadStatus.Reset;

                for (; version < currentVersion; version++)
                {
                    if (!migrations.TryGetValue(version, out var migrate)) return SaveLoadStatus.Reset;
                    migrate(root);
                    root["version"] = version + 1;
                }

                RemoveNulls(root);
                data = root.ToObject<SaveData>();
                return SaveLoadStatus.Loaded;
            }
            catch (Exception e) when (e is JsonException || e is FormatException || e is InvalidCastException || e is ArgumentException || e is OverflowException)
            {
                return SaveLoadStatus.Reset;
            }
        }
    }
}
