using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    /// <summary>Which falls are worth a slow close-up.</summary>
    public static class KillCamRule
    {
        public static bool Worthy(KillCamTuning tuning, UnitCategory category, bool lastStanding, float sinceLast) =>
            lastStanding || sinceLast >= tuning.cooldownSeconds && tuning.categories.Contains(category);
    }
}
