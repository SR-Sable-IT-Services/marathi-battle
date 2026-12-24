using System;
using System.Collections.Generic;
using System.Linq;
using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Meta;
using GanimiKava.Services;
using GanimiKava.UI;
using UnityEngine.UIElements;

namespace GanimiKava.Player
{
    /// <summary>Daily mission, upgrades and achievements pages.</summary>
    public static class MetaMenus
    {
        private static string Say(GameServices services, string key) =>
            services.Content.Text(key, services.Save.Data.settings.language);

        /// <summary>What it takes to open a locked unit.</summary>
        public static string Requirement(GameServices services, Unit unit)
        {
            var content = services.Content;
            var rule = unit.unlock;
            switch (rule.type)
            {
                case UnlockType.Rank:
                    return $"{Say(services, "unlock.rank")}: {Say(services, content.Ranks[rule.targetId].nameKey)}";
                case UnlockType.LevelClear:
                    return $"{Say(services, "unlock.level")}: {Say(services, content.Levels[rule.targetId].nameKey)}";
                default:
                    return $"{Say(services, "unlock.buy")}: {rule.costHons}";
            }
        }

        public static void ShowDaily(VisualElement root, GameServices services, Action back)
        {
            var content = services.Content;
            var data = services.Save.Data;
            var date = Daily.Today(DateTime.Now);
            var variant = Daily.For(content, data, date);

            var page = new Page(root, Say(services, "menu.daily"), Say(services, "menu.back"), () =>
            {
                root.Clear();
                back();
            });
            page.Text(Say(services, content.Levels[variant.levelId].nameKey), 44);
            page.Text($"{Say(services, content.Conditions[variant.conditionId].nameKey)}    "
                      + $"{Say(services, "daily.enemies")}: {Math.Round(variant.enemyMultiplier * 100f)}%");
            page.Text($"{Say(services, "daily.streak")}: {Daily.Streak(data, date)}");
            if (Daily.Done(data, date)) page.Text(Say(services, "daily.done"), 30);
            page.Add(Say(services, "menu.start"), () => AppRunner.Play(new PlayRequest
            {
                levelId = variant.levelId, difficultyId = "normal", daily = variant
            }));
        }

        public static void ShowUpgrades(VisualElement root, GameServices services, Action back)
        {
            var content = services.Content;
            var data = services.Save.Data;
            var page = new Page(root, Say(services, "menu.upgrades"), Say(services, "menu.back"), () =>
            {
                root.Clear();
                back();
            });
            page.Text($"{Say(services, "result.hons")}: {data.hons}");

            void Again()
            {
                page.Close();
                ShowUpgrades(root, services, back);
            }

            void Bought(PurchaseResult result, string itemId, int cost)
            {
                if (result != PurchaseResult.Ok) return;
                services.Save.Save();
                services.Analytics.Log(AnalyticsEvents.UpgradeBought,
                    new Dictionary<string, object> { { "item", itemId }, { "level", Progression.Level(content, data, itemId) } });
                services.Analytics.Log(AnalyticsEvents.HonsSpent,
                    new Dictionary<string, object> { { "item", itemId }, { "hons", cost } });
                Again();
            }

            void Row(string itemId, string name)
            {
                var max = Progression.MaxLevel(content, itemId);
                if (content.Units.TryGetValue(itemId, out var unit) && !Progression.IsUnlocked(content, data, unit))
                {
                    var cost = unit.unlock.costHons;
                    var forSale = unit.unlock.type == UnlockType.Purchase && data.hons >= cost;
                    page.Add($"{name}\n{Requirement(services, unit)}",
                        () => Bought(Progression.BuyUnit(content, data, itemId), itemId, cost), 900, forSale);
                    return;
                }
                if (max == 0) return;

                var next = Progression.NextUpgrade(content, data, itemId);
                var detail = next == null ? Say(services, "upgrade.max") : $"{Say(services, "result.hons")} {next.costHons}";
                page.Add($"{name}\n{Say(services, "upgrade.level")} {Progression.Level(content, data, itemId)}/{max}    {detail}",
                    () => Bought(Progression.BuyUpgrade(content, data, itemId), itemId, next.costHons), 900,
                    next != null && data.hons >= next.costHons);
            }

            foreach (var unit in content.Units.Values.Where(u => u.role != UnitRole.Enemy).OrderBy(u => u.role).ThenBy(u => u.planCost))
                Row(unit.id, Say(services, unit.nameKey));
            foreach (var trap in content.Traps.Values.OrderBy(t => t.planCost))
                Row(trap.id, Say(services, trap.nameKey));
        }

        public static void ShowAchievements(VisualElement root, GameServices services, Action back)
        {
            var data = services.Save.Data;
            var page = new Page(root, Say(services, "menu.achievements"), Say(services, "menu.back"), () =>
            {
                root.Clear();
                back();
            });
            foreach (var a in services.Content.Achievements.Values.OrderBy(a => a.target))
            {
                data.achievementProgress.TryGetValue(a.id, out var progress);
                var done = progress >= a.target;
                var label = page.Text($"{Say(services, a.nameKey)}  —  {Math.Min(progress, a.target)}/{a.target}\n"
                                      + $"{Say(services, a.descriptionKey)}  (+{a.rewardHons})", 32);
                if (done) label.style.color = Page.Accent;
            }
        }
    }
}
