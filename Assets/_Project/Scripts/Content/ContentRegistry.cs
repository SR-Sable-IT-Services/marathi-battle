using System.Collections.Generic;

namespace GanimiKava.Content
{
    public sealed class ContentRegistry
    {
        public const string Marathi = "mr";
        public const string English = "en";

        public int ContentVersion;
        public readonly Dictionary<string, TextEntry> Texts = new Dictionary<string, TextEntry>();
        public readonly Dictionary<string, DifficultyProfile> Difficulties = new Dictionary<string, DifficultyProfile>();
        public readonly Dictionary<string, Weapon> Weapons = new Dictionary<string, Weapon>();
        public readonly Dictionary<string, Ability> Abilities = new Dictionary<string, Ability>();
        public readonly Dictionary<string, Unit> Units = new Dictionary<string, Unit>();
        public readonly Dictionary<string, Trap> Traps = new Dictionary<string, Trap>();
        public readonly Dictionary<string, Condition> Conditions = new Dictionary<string, Condition>();
        public readonly Dictionary<string, UpgradeCurve> UpgradeCurves = new Dictionary<string, UpgradeCurve>();
        public readonly Dictionary<string, Rank> Ranks = new Dictionary<string, Rank>();
        public readonly Dictionary<string, Achievement> Achievements = new Dictionary<string, Achievement>();
        public readonly Dictionary<string, Chapter> Chapters = new Dictionary<string, Chapter>();
        public readonly Dictionary<string, Level> Levels = new Dictionary<string, Level>();
        public readonly Dictionary<string, ControlButton> Controls = new Dictionary<string, ControlButton>();
        public PlayerTuning Player;
        public CameraTuning Camera;
        public AnimationTuning Animation;
        public CombatTuning Combat;
        public AiTuning Ai;
        public AmbushTuning Ambush;
        public OptionsTuning Options;
        public FeedbackTuning Feedback;
        public SceneryTuning Scenery;
        public readonly Dictionary<string, Behavior> Behaviors = new Dictionary<string, Behavior>();
        public Economy Economy;
        public DailyChallenge Daily;

        /// <summary>Returns the key itself when missing, so gaps are visible on screen.</summary>
        public string Text(string key, string language = Marathi)
        {
            if (key == null || !Texts.TryGetValue(key, out var entry)) return key;
            return language == English ? entry.en : entry.mr;
        }
    }
}
