using GanimiKava.Meta;

namespace GanimiKava.Player
{
    /// <summary>What the menu asks the level runner to play.</summary>
    public sealed class PlayRequest
    {
        public string levelId;
        public string difficultyId;
        /// <summary>Null takes the level's first hero.</summary>
        public string heroId;
        /// <summary>Set for the daily challenge.</summary>
        public Daily.Variant daily;
    }
}
