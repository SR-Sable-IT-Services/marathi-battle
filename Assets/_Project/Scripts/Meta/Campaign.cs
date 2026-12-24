using System.Collections.Generic;
using System.Linq;
using GanimiKava.Content;

namespace GanimiKava.Meta
{
    /// <summary>The order of levels and which are open.</summary>
    public static class Campaign
    {
        public static List<Chapter> Chapters(ContentRegistry content) =>
            content.Chapters.Values.OrderBy(c => c.order).ToList();

        public static List<string> Levels(ContentRegistry content) =>
            Chapters(content).SelectMany(c => c.levelIds).ToList();

        /// <summary>The first level is open; each other opens when the one before is cleared on any difficulty.</summary>
        public static bool IsOpen(ContentRegistry content, SaveData save, string levelId)
        {
            var levels = Levels(content);
            var index = levels.IndexOf(levelId);
            if (index < 0) return false;
            if (index == 0) return true;
            return content.Difficulties.Keys.Any(d => save.IsCleared(levels[index - 1], d));
        }

        public static int Stars(SaveData save, string levelId, string difficultyId) =>
            save.levels.TryGetValue(levelId, out var byDifficulty) && byDifficulty.TryGetValue(difficultyId, out var record)
                ? record.stars
                : 0;

        public static int BestStars(SaveData save, string levelId) =>
            save.levels.TryGetValue(levelId, out var byDifficulty) && byDifficulty.Count > 0
                ? byDifficulty.Values.Max(r => r.stars)
                : 0;
    }
}
