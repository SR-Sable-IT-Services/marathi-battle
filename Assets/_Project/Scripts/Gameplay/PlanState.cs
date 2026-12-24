using System;
using System.Collections.Generic;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    /// <summary>Which squad or trap sits in which spot, within the budget.</summary>
    public sealed class PlanState
    {
        private readonly Level level;
        private readonly ContentRegistry content;
        private readonly Func<string, bool> unlocked;
        private readonly Dictionary<string, string> choices = new Dictionary<string, string>();

        public int Budget { get; }
        public int Spent { get; private set; }
        public int Left => Budget - Spent;
        /// <summary>Spot id to squad unit id or trap id.</summary>
        public IReadOnlyDictionary<string, string> Choices => choices;

        public PlanState(Level level, ContentRegistry content, DifficultyProfile difficulty, Func<string, bool> unlocked = null)
        {
            this.unlocked = unlocked;
            this.level = level;
            this.content = content;
            Budget = DifficultyScaler.PlanBudget(level.planBudget, difficulty);
        }

        public string At(string spotId) => choices.TryGetValue(spotId, out var id) ? id : null;

        public int Cost(string itemId) =>
            content.Traps.TryGetValue(itemId, out var trap) ? trap.planCost : content.Units[itemId].planCost;

        /// <summary>Everything that may go in a spot, whether or not it is affordable.</summary>
        public List<string> Options(string spotId)
        {
            foreach (var spot in level.coverSpots)
                if (spot.id == spotId)
                    return unlocked == null ? new List<string>(level.squadIds) : level.squadIds.FindAll(id => unlocked(id));

            var options = new List<string>();
            foreach (var spot in level.trapSpots)
            {
                if (spot.id != spotId) continue;
                foreach (var id in level.trapIds)
                    if (spot.allowedTypes.Contains(content.Traps[id].type)) options.Add(id);
            }
            return options;
        }

        /// <summary>Changes a spot to the next thing that can be paid for, or back to empty.</summary>
        /// <returns>The new choice, or null for empty.</returns>
        public string Cycle(string spotId)
        {
            var options = Options(spotId);
            var current = At(spotId);
            var funds = Left + (current == null ? 0 : Cost(current));

            string next = null;
            for (var i = current == null ? 0 : options.IndexOf(current) + 1; i < options.Count; i++)
            {
                if (Cost(options[i]) > funds) continue;
                next = options[i];
                break;
            }

            if (next == null) choices.Remove(spotId);
            else choices[spotId] = next;
            Spent = Budget - funds + (next == null ? 0 : Cost(next));
            return next;
        }
    }
}
