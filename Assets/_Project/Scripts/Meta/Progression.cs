using System;
using System.Collections.Generic;
using System.Linq;
using GanimiKava.Content;

namespace GanimiKava.Meta
{
    public enum PurchaseResult { Ok, Maxed, Locked, NotEnoughHons, NotForSale }

    /// <summary>Ranks, unlocks and upgrades: everything hons and XP buy.</summary>
    public static class Progression
    {
        public static Rank RankFor(ContentRegistry content, int xp) =>
            content.Ranks.Values.Where(r => r.xpRequired <= xp).OrderByDescending(r => r.xpRequired).FirstOrDefault();

        public static Rank NextRank(ContentRegistry content, int xp) =>
            content.Ranks.Values.Where(r => r.xpRequired > xp).OrderBy(r => r.xpRequired).FirstOrDefault();

        public static bool IsUnlocked(ContentRegistry content, SaveData save, Unit unit)
        {
            var rule = unit.unlock;
            if (rule == null) return true;
            switch (rule.type)
            {
                case UnlockType.LevelClear:
                    return content.Difficulties.Keys.Any(d => save.IsCleared(rule.targetId, d));
                case UnlockType.Rank:
                    return content.Ranks.TryGetValue(rule.targetId, out var rank) && save.xp >= rank.xpRequired;
                case UnlockType.Purchase:
                    return save.unlockedUnits.Contains(unit.id);
                default:
                    return true;
            }
        }

        public static PurchaseResult BuyUnit(ContentRegistry content, SaveData save, string unitId)
        {
            var unit = content.Units[unitId];
            if (unit.unlock == null || unit.unlock.type != UnlockType.Purchase) return PurchaseResult.NotForSale;
            if (IsUnlocked(content, save, unit)) return PurchaseResult.Maxed;
            if (save.hons < unit.unlock.costHons) return PurchaseResult.NotEnoughHons;
            save.hons -= unit.unlock.costHons;
            save.unlockedUnits.Add(unitId);
            return PurchaseResult.Ok;
        }

        private static UpgradeCurve CurveFor(ContentRegistry content, string itemId)
        {
            var id = content.Units.TryGetValue(itemId, out var unit) ? unit.upgradeCurveId
                : content.Traps.TryGetValue(itemId, out var trap) ? trap.upgradeCurveId
                : null;
            return id != null && content.UpgradeCurves.TryGetValue(id, out var curve) ? curve : null;
        }

        public static int MaxLevel(ContentRegistry content, string itemId) => CurveFor(content, itemId)?.levels.Count ?? 0;

        /// <summary>Levels bought, kept within what the content now offers.</summary>
        public static int Level(ContentRegistry content, SaveData save, string itemId) =>
            save.upgrades.TryGetValue(itemId, out var level)
                ? Math.Max(0, Math.Min(level, MaxLevel(content, itemId)))
                : 0;

        /// <returns>Null when there is nothing left to buy.</returns>
        public static UpgradeLevel NextUpgrade(ContentRegistry content, SaveData save, string itemId)
        {
            var level = Level(content, save, itemId);
            return level < MaxLevel(content, itemId) ? CurveFor(content, itemId).levels[level] : null;
        }

        public static PurchaseResult BuyUpgrade(ContentRegistry content, SaveData save, string itemId)
        {
            if (content.Units.TryGetValue(itemId, out var unit) && !IsUnlocked(content, save, unit))
                return PurchaseResult.Locked;
            var next = NextUpgrade(content, save, itemId);
            if (next == null) return PurchaseResult.Maxed;
            if (save.hons < next.costHons) return PurchaseResult.NotEnoughHons;
            save.hons -= next.costHons;
            save.upgrades[itemId] = Level(content, save, itemId) + 1;
            return PurchaseResult.Ok;
        }

        /// <summary>The unit as the player has upgraded it.</summary>
        public static Unit Upgraded(ContentRegistry content, SaveData save, Unit unit)
        {
            var level = Level(content, save, unit.id);
            if (level == 0) return unit;
            var by = CurveFor(content, unit.id).levels[level - 1];
            return unit.WithStats(new UnitStats
            {
                health = unit.stats.health * by.healthMultiplier,
                speed = unit.stats.speed,
                damage = unit.stats.damage * by.damageMultiplier,
                range = unit.stats.range,
                stamina = unit.stats.stamina * by.staminaMultiplier
            });
        }

        public static Trap Upgraded(ContentRegistry content, SaveData save, Trap trap)
        {
            var level = Level(content, save, trap.id);
            return level == 0 ? trap : trap.WithDamage(trap.damage * CurveFor(content, trap.id).levels[level - 1].damageMultiplier);
        }
    }
}
