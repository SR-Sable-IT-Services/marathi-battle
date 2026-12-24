using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GanimiKava.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace GanimiKava.Content
{
    public sealed class ContentLoadResult
    {
        /// <summary>Null when any error was found: content is accepted whole or not at all.</summary>
        public ContentRegistry Registry;
        public readonly List<string> Errors = new List<string>();
        public bool Success => Registry != null;
    }

    public sealed class ContentLoader
    {
        public const int SupportedSchemaVersion = 1;
        public const string ManifestPath = "manifest.json";

        private static readonly JsonSerializer Serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy(false, false) },
            MissingMemberHandling = MissingMemberHandling.Error,
            Converters = { new StringEnumConverter(new CamelCaseNamingStrategy(), false) }
        });

        private readonly IContentSource source;

        public ContentLoader(IContentSource source)
        {
            this.source = source ?? throw new ArgumentNullException(nameof(source));
        }

        public async Task<ContentLoadResult> LoadAsync()
        {
            var result = new ContentLoadResult();
            var errors = result.Errors;
            var registry = new ContentRegistry();

            var manifestJson = await Read(ManifestPath, errors);
            var manifest = manifestJson == null ? null : Convert<Manifest>(manifestJson, ManifestPath, errors);
            if (manifest == null) return result;

            if (manifest.schemaVersion != SupportedSchemaVersion)
            {
                errors.Add($"{ManifestPath}: schemaVersion {manifest.schemaVersion} is not supported (expected {SupportedSchemaVersion}).");
                return result;
            }

            registry.ContentVersion = manifest.contentVersion;

            foreach (var file in manifest.files)
            {
                if (file.path.Contains("..") || file.path.StartsWith("/") || file.path.Contains(":"))
                {
                    errors.Add($"{ManifestPath}: unsafe path '{file.path}'.");
                    continue;
                }

                var json = await Read(file.path, errors);
                if (json != null) Add(registry, file, json, errors);
            }

            if (errors.Count == 0) errors.AddRange(ContentValidator.Validate(registry));
            if (errors.Count == 0) result.Registry = registry;
            return result;
        }

        private static void Add(ContentRegistry r, ManifestFile file, JObject json, List<string> errors)
        {
            var path = file.path;
            switch (file.type)
            {
                case "strings": AddItems(r.Texts, json, path, errors); break;
                case "difficulty": AddItems(r.Difficulties, json, path, errors); break;
                case "weapons": AddItems(r.Weapons, json, path, errors); break;
                case "abilities": AddItems(r.Abilities, json, path, errors); break;
                case "units": AddItems(r.Units, json, path, errors); break;
                case "traps": AddItems(r.Traps, json, path, errors); break;
                case "conditions": AddItems(r.Conditions, json, path, errors); break;
                case "upgradeCurves": AddItems(r.UpgradeCurves, json, path, errors); break;
                case "ranks": AddItems(r.Ranks, json, path, errors); break;
                case "achievements": AddItems(r.Achievements, json, path, errors); break;
                case "chapters": AddItems(r.Chapters, json, path, errors); break;
                case "level": AddItem(r.Levels, Convert<Level>(json, path, errors), path, errors); break;
                case "controls": AddItems(r.Controls, json, path, errors); break;
                case "player": SetSingle(ref r.Player, Convert<PlayerTuning>(json, path, errors), path, errors); break;
                case "camera": SetSingle(ref r.Camera, Convert<CameraTuning>(json, path, errors), path, errors); break;
                case "animation": SetSingle(ref r.Animation, Convert<AnimationTuning>(json, path, errors), path, errors); break;
                case "combat": SetSingle(ref r.Combat, Convert<CombatTuning>(json, path, errors), path, errors); break;
                case "ai": SetSingle(ref r.Ai, Convert<AiTuning>(json, path, errors), path, errors); break;
                case "behaviors": AddItems(r.Behaviors, json, path, errors); break;
                case "ambush": SetSingle(ref r.Ambush, Convert<AmbushTuning>(json, path, errors), path, errors); break;
                case "options": SetSingle(ref r.Options, Convert<OptionsTuning>(json, path, errors), path, errors); break;
                case "scenery": SetSingle(ref r.Scenery, Convert<SceneryTuning>(json, path, errors), path, errors); break;
                case "feedback": SetSingle(ref r.Feedback, Convert<FeedbackTuning>(json, path, errors), path, errors); break;
                case "economy": SetSingle(ref r.Economy, Convert<Economy>(json, path, errors), path, errors); break;
                case "daily": SetSingle(ref r.Daily, Convert<DailyChallenge>(json, path, errors), path, errors); break;
                default: errors.Add($"{ManifestPath}: unknown file type '{file.type}' for '{path}'."); break;
            }
        }

        private static void AddItems<T>(Dictionary<string, T> target, JObject json, string path, List<string> errors)
            where T : class, IContentItem
        {
            if (!(json["items"] is JArray items))
            {
                errors.Add($"{path}: expected an \"items\" array.");
                return;
            }

            for (var i = 0; i < items.Count; i++)
            {
                var where = $"{path}: items[{i}]";
                if (items[i] is JObject item)
                    AddItem(target, Convert<T>(item, $"{where} (id '{item["id"]}')", errors), where, errors);
                else
                    errors.Add($"{where}: expected an object.");
            }
        }

        private static void AddItem<T>(Dictionary<string, T> target, T item, string where, List<string> errors)
            where T : class, IContentItem
        {
            if (item == null) return;
            if (target.ContainsKey(item.Id)) errors.Add($"{where}: duplicate id '{item.Id}'.");
            else target.Add(item.Id, item);
        }

        private static void SetSingle<T>(ref T target, T value, string path, List<string> errors) where T : class
        {
            if (value == null) return;
            if (target != null) errors.Add($"{path}: {typeof(T).Name} is defined twice.");
            else target = value;
        }

        private static T Convert<T>(JObject json, string where, List<string> errors) where T : class
        {
            try
            {
                return json.ToObject<T>(Serializer);
            }
            catch (JsonException e)
            {
                errors.Add($"{where}: {e.Message}");
                return null;
            }
        }

        private async Task<JObject> Read(string path, List<string> errors)
        {
            try
            {
                // Some Windows editors add a byte order mark, which the parser rejects.
                var json = JObject.Parse((await source.ReadTextAsync(path)).TrimStart('\uFEFF'));
                var empty = json.Descendants().FirstOrDefault(t => t.Type == JTokenType.Null && t.Parent is JArray);
                if (empty == null) return json;

                errors.Add($"{path}: {empty.Path} is null; lists cannot contain empty entries.");
                return null;
            }
            catch (Exception e)
            {
                errors.Add($"{path}: {e.Message}");
                return null;
            }
        }
    }
}
