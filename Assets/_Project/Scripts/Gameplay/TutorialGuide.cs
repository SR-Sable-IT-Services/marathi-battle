using System.Collections.Generic;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    /// <summary>Which tutorial hint is showing, and what completes it.</summary>
    public sealed class TutorialGuide
    {
        private readonly IReadOnlyList<TutorialStep> steps;
        private int next;

        public TutorialGuide(IReadOnlyList<TutorialStep> steps) { this.steps = steps; }

        public TutorialStep Current => next < steps.Count ? steps[next] : null;

        /// <returns>The step just completed, or null.</returns>
        public TutorialStep Notify(TutorialTrigger trigger)
        {
            // Changing phase makes earlier hints pointless, so it may skip them.
            var skips = trigger == TutorialTrigger.PlanOpened || trigger == TutorialTrigger.Began
                        || trigger == TutorialTrigger.AmbushSprung || trigger == TutorialTrigger.Won;
            for (var i = next; i < steps.Count; i++)
            {
                if (steps[i].trigger == trigger)
                {
                    next = i + 1;
                    return steps[i];
                }
                if (!skips) break;
            }
            return null;
        }
    }
}
