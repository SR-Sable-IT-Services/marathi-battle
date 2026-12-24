using System.Collections.Generic;
using Newtonsoft.Json;

// Every field is required unless marked otherwise, so a missing value is an error and never a silent zero.
namespace GanimiKava.Content
{
    public interface IContentItem { string Id { get; } }

    [JsonObject(ItemRequired = Required.Always)]
    [System.Serializable]
    public abstract class ContentItem : IContentItem
    {
        public string id;
        [JsonIgnore] public string Id => id;
    }

    public sealed class TextEntry : ContentItem
    {
        public string mr;
        public string en;
    }

    [System.Serializable]
    public sealed class DifficultyProfile : ContentItem
    {
        public string nameKey;
        public int order;
        [JsonProperty(Required = Required.Default)] public string unlockAfter;
        public float enemyCountMultiplier;
        public float accuracyMultiplier;
        public float reactionTimeMultiplier;
        public float visionRangeMultiplier;
        public float alertSpeedMultiplier;
        public float reinforcementTimeMultiplier;
        public float damageTakenMultiplier;
        public float budgetMultiplier;
        public float aimAssist;
        public float honsMultiplier;
        [JsonProperty(Required = Required.Default)] public string badgeId;

        /// <summary>The same profile with more or fewer enemies, for the daily challenge.</summary>
        public DifficultyProfile WithEnemies(float multiplier)
        {
            var copy = (DifficultyProfile)MemberwiseClone();
            copy.enemyCountMultiplier *= multiplier;
            return copy;
        }
    }

    public enum WeaponType { Melee, Bow, Thrown }

    public sealed class Weapon : ContentItem
    {
        public string nameKey;
        public WeaponType type;
        public float damage;
        public float range;
        public float cooldown;
        public float staminaCost;
        public int comboHits;
        [JsonProperty(Required = Required.Default)] public float projectileSpeed;
        [JsonProperty(Required = Required.Default)] public int ammo;
        public string assetKey;
    }

    public enum AbilityEffect { Rally, HoldGround }

    public sealed class Ability : ContentItem
    {
        public string nameKey;
        public string descriptionKey;
        public AbilityEffect effect;
        public float cooldown;
        public Dictionary<string, float> parameters;
    }

    public enum UnitRole { Hero, Squad, Enemy }

    public enum UnitCategory
    {
        Commander, Spearman, Archer, Slinger, LightCavalry,
        Infantry, HeavyCavalry, Elephant, Artillery, Scout, SupplyCart
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class UnitStats
    {
        public float health;
        public float speed;
        /// <summary>Multiplier on weapon damage.</summary>
        public float damage;
        /// <summary>Multiplier on weapon range.</summary>
        public float range;
        public float stamina;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class Perception
    {
        public float visionRange;
        public float visionAngle;
        public float reactionSeconds;
        public float accuracy;
        public bool detectsHidden;
    }

    public enum UnlockType { Default, LevelClear, Rank, Purchase }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class UnlockRule
    {
        public UnlockType type;
        [JsonProperty(Required = Required.Default)] public string targetId;
        [JsonProperty(Required = Required.Default)] public int costHons;
    }

    public sealed class Unit : ContentItem
    {
        public string nameKey;
        public UnitRole role;
        public UnitCategory category;
        public string assetKey;
        public string animationSetKey;
        public List<string> weaponIds;
        public UnitStats stats;
        /// <summary>Required for enemies.</summary>
        [JsonProperty(Required = Required.Default)] public Perception perception;
        /// <summary>Required for enemies.</summary>
        [JsonProperty(Required = Required.Default)] public string behaviorId;
        [JsonProperty(Required = Required.Default)] public string abilityId;
        [JsonProperty(Required = Required.Default)] public UnlockRule unlock;
        [JsonProperty(Required = Required.Default)] public string upgradeCurveId;
        /// <summary>Plan-phase price of one squad.</summary>
        [JsonProperty(Required = Required.Default)] public int planCost;
        [JsonProperty(Required = Required.Default)] public int squadSize;
        /// <summary>Loot points dropped by an enemy.</summary>
        [JsonProperty(Required = Required.Default)] public int loot;

        public Unit WithStats(UnitStats upgraded)
        {
            var copy = (Unit)MemberwiseClone();
            copy.stats = upgraded;
            return copy;
        }
    }

    public enum TrapType { Rockslide, RollingLogs, GrassFire, BridgeCut, Smoke }

    public sealed class Trap : ContentItem
    {
        public string nameKey;
        public TrapType type;
        public int planCost;
        public float damage;
        public float radius;
        public float durationSeconds;
        /// <summary>Warning time between pulling the trap and it striking.</summary>
        public float delaySeconds;
        public float knockbackMetres;
        public string assetKey;
        /// <summary>Absent for traps that cannot be upgraded.</summary>
        [JsonProperty(Required = Required.Default)] public string upgradeCurveId;

        public Trap WithDamage(float upgraded)
        {
            var copy = (Trap)MemberwiseClone();
            copy.damage = upgraded;
            return copy;
        }
    }

    public sealed class Condition : ContentItem
    {
        public string nameKey;
        public float visionRangeMultiplier;
        public float moveSpeedMultiplier;
        public bool torchesRevealUnits;
        public bool rain;
        /// <summary>Colours are #rrggbb.</summary>
        public string sunColor;
        public float sunIntensity;
        public string ambientColor;
        public string fogColor;
        public float fogDensity;
        public string environmentAssetKey;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class UpgradeLevel
    {
        public int costHons;
        public float healthMultiplier;
        public float damageMultiplier;
        public float staminaMultiplier;
    }

    public sealed class UpgradeCurve : ContentItem
    {
        public List<UpgradeLevel> levels;
    }

    public sealed class Rank : ContentItem
    {
        public string nameKey;
        public int xpRequired;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class Economy
    {
        public int startingHons;
        public int honsPerStar;
        public float honsPerLootPoint;
        public int xpPerStar;
    }

    public enum AchievementStat { LevelsCleared, EnemiesDefeated, LootCollected, UnspottedClears, TrapsUsed }

    public sealed class Achievement : ContentItem
    {
        public string nameKey;
        public string descriptionKey;
        public AchievementStat stat;
        public int target;
        public int rewardHons;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class DailyChallenge
    {
        public List<string> levelPool;
        public List<string> conditionIds;
        public List<float> enemyMultipliers;
        public int rewardHons;
        /// <summary>Extra hons by streak day; the last entry repeats.</summary>
        public List<int> streakBonusHons;
    }

    public sealed class Chapter : ContentItem
    {
        public string nameKey;
        public int order;
        public List<string> levelIds;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class Pose
    {
        public float[] position;
        public float rotationY;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class TerrainPiece
    {
        public string assetKey;
        public float[] position;
        public float rotationY;
        public float scale;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class EnemyPath
    {
        public string id;
        public List<float[]> points;
        /// <summary>Walkers go round again instead of leaving, as guards in a camp do.</summary>
        [JsonProperty(Required = Required.Default)] public bool loop;
    }

    public enum CoverType { Bush, Rock, Ridge, TreeLine, TallGrass }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class CoverSpot
    {
        public string id;
        public CoverType type;
        public float[] position;
        public float radius;
        /// <summary>0 = fully exposed, 1 = fully hidden.</summary>
        public float concealment;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class WaveGroup
    {
        public string unitId;
        public int count;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class Wave
    {
        public float delaySeconds;
        public string pathId;
        public List<WaveGroup> groups;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class Zone
    {
        public float[] position;
        public float radius;
    }

    public enum StarGoalType { LootCollected, EnemyLosses, UnitsSurvived, Stealth }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class StarGoal
    {
        public StarGoalType type;
        /// <summary>Fraction 0..1. For Stealth: 1 = never spotted before the ambush.</summary>
        public float threshold;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class Reward
    {
        public int hons;
        public int xp;
    }

    public enum LevelMode { Ambush, HoldPass, Raid }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class TrapSpot
    {
        public string id;
        public float[] position;
        public List<TrapType> allowedTypes;
    }

    public enum TutorialTrigger { PlanOpened, UnitPlaced, Began, Moved, Crouched, AmbushSprung, Attacked, Ordered, Won }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class TutorialStep
    {
        public string id;
        public string textKey;
        public TutorialTrigger trigger;
    }

    public sealed class Level : ContentItem
    {
        public LevelMode mode;
        /// <summary>HoldPass only: how long the pass must be held.</summary>
        [JsonProperty(Required = Required.Default)] public float holdSeconds;
        public List<TrapSpot> trapSpots;
        public string chapterId;
        public string nameKey;
        public string storyKey;
        public string conditionId;
        public List<string> heroIds;
        public List<string> squadIds;
        public List<string> trapIds;
        public int planBudget;
        public float reinforcementSeconds;
        /// <summary>Fraction of the convoy that must fall for an escape to count as victory.</summary>
        public float winEnemyLosses;
        public Pose heroSpawn;
        public List<TerrainPiece> terrain;
        public List<EnemyPath> paths;
        /// <summary>Hints shown one after another; empty outside the tutorial.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public List<TutorialStep> tutorial = new List<TutorialStep>();
        public List<CoverSpot> coverSpots;
        public List<Wave> waves;
        /// <summary>Arrive when the alarm timer runs out; delaySeconds counts from then.</summary>
        public List<Wave> reinforcements;
        public List<Zone> escapeZones;
        public List<StarGoal> starGoals;
        public Reward reward;

        public Level WithCondition(string condition)
        {
            var copy = (Level)MemberwiseClone();
            copy.conditionId = condition;
            return copy;
        }
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class PlayerTuning
    {
        public float sprintMultiplier;
        public float crouchMultiplier;
        public float turnDegreesPerSecond;
        public float sprintStaminaPerSecond;
        public float staminaRegenPerSecond;
        public float staminaRegenDelaySeconds;
        public float minStaminaToSprint;
        public float dodgeStaminaCost;
        public float dodgeDistance;
        public float dodgeSeconds;
        public float dodgeCooldownSeconds;
        public float movingConcealmentMultiplier;
        public float gravity;
        public float standingHeight;
        public float crouchingHeight;
        public float bodyRadius;
        public float joystickDeadZone;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class CameraTuning
    {
        public float distance;
        public float shoulderOffset;
        public float armLength;
        public float pivotHeight;
        public float crouchPivotHeight;
        public float fieldOfView;
        public float yawDegreesPerPixel;
        public float pitchDegreesPerPixel;
        public float minPitch;
        public float maxPitch;
        public float damping;
        public float collisionRadius;
        public float overheadHeight;
        public float overheadPitch;
        public float panMetresPerPixel;
    }

    /// <summary>Blend points are movement speed divided by the unit's base speed.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class AnimationTuning
    {
        public float walkBlend;
        public float runBlend;
        public float sprintBlend;
        public float crouchWalkBlend;
        public float transitionSeconds;
        public float dampSeconds;
        public FigureTuning figure;
    }

    /// <summary>Colours and motion of the code-built figures used until real models exist.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class FigureTuning
    {
        public string heroColor, squadColor, enemyColor, skinColor, metalColor, woodColor, mountColor, elephantColor;
        /// <summary>Ground covered by two steps.</summary>
        public float strideMetres;
        public float legSwingDegrees;
        public float armSwingDegrees;
        public float crouchDrop;
        public float attackSeconds, shootSeconds, hitSeconds, dodgeSeconds, fallSeconds;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class CombatTuning
    {
        public float meleeArcDegrees;
        /// <summary>Point in a swing where the hit lands, 0..1.</summary>
        public float hitAtFraction;
        public float comboWindowSeconds;
        /// <summary>Extra damage per combo step, as a fraction.</summary>
        public float comboDamageStep;
        public float finisherRecoverySeconds;
        public float attackMoveMultiplier;
        public float hitStunSeconds;
        public float knockbackMetres;
        public float finisherKnockbackMetres;
        public float knockbackSeconds;
        /// <summary>Widest angle aim-assist reaches at full strength.</summary>
        public float aimAssistDegrees;
        public float meleeAssistDegrees;
        public float meleeAssistRangeMultiplier;
        public float projectileRadius;
        public float projectileGravity;
        public float projectileLifetimeSeconds;
        public float resultDelaySeconds;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class AiTuning
    {
        public float suspiciousAt;
        public float awarenessDecayPerSecond;
        /// <summary>How much slower a target at the edge of vision is noticed, 0..1.</summary>
        public float distanceFalloff;
        public float closeSenseRadius;
        /// <summary>Scouts multiply a target's concealment by this.</summary>
        public float hiddenSightMultiplier;
        public float torchRadius;
        public float eyeHeight;
        public float noiseSprint;
        public float noiseWalk;
        public float noiseCrouch;
        public float noiseAttack;
        public float noiseImpact;
        public float loseSightSeconds;
        public float searchSeconds;
        public float searchRadius;
        public float callForHelpRadius;
        public float callDelaySeconds;
        public float flankMetres;
        public float fireFearRadius;
        public float fleeMetres;
        public float rangedRangeFraction;
        public float maxSpreadDegrees;
        public float patrolSpeedFraction;
        public float searchSpeedFraction;
        public float arriveMetres;
        public float attackPauseSeconds;
        /// <summary>How often each enemy looks around.</summary>
        public float senseSeconds;
    }

    public sealed class Behavior : ContentItem
    {
        public bool fights;
        public bool flanks;
        public bool flees;
        public bool fearsFire;
        public bool callsForHelp;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class AmbushTuning
    {
        public float slowScale;
        /// <summary>Real seconds, not slowed game seconds.</summary>
        public float slowSeconds;
        public float slowEaseSeconds;
        public float surpriseStunSeconds;
        public float punchFieldOfView;
        public float punchSeconds;
        public float shakeMetres;
        public float squadEngageRadius;
        public float squadDefendRadius;
        public float squadFlankMetres;
        public float squadSpacing;
        /// <summary>How long the hero waits in an escape zone for stragglers.</summary>
        public float escapeWaitSeconds;
        /// <summary>Time left to escape after reinforcements arrive.</summary>
        public float escapeGraceSeconds;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class GraphicsPreset
    {
        public string id;
        public string nameKey;
        public float renderScale;
        public float shadowDistance;
        public int msaa;
    }

    /// <summary>The choices offered in Settings.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class OptionsTuning
    {
        public float sensitivityMin;
        public float sensitivityMax;
        public float sensitivityStep;
        public float volumeStep;
        public List<int> frameRates;
        public float controlScaleMin;
        public float controlScaleMax;
        public float controlScaleStep;
        public List<GraphicsPreset> graphics;
    }

    public enum SoundId { Horn, Swing, Hit, Arrow, Rockfall, Fire, Alarm, Victory, Defeat, Tap, MusicCalm, MusicBattle }

    public enum EffectId { Hit, Rock, Dust, Fire, Smoke, Rain }

    /// <summary>A sound, described so it can be made in code until a recording replaces it.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class Sound
    {
        /// <summary>snake_case form of a <see cref="SoundId"/>; also the name of the recording that replaces it.</summary>
        public string id;
        public float seconds;
        public float startHz;
        public float endHz;
        /// <summary>0 = pure tone, 1 = pure noise.</summary>
        public float noise;
        public float attackSeconds;
        public float decay;
        public float volume;
        public bool loop;
        /// <summary>Times the voice restarts; once at 0 when absent.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public List<float> beats = new List<float>();
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class Effect
    {
        public EffectId id;
        public string color;
        /// <summary>Particles per burst, or per second for lasting effects.</summary>
        public int count;
        public float size;
        public float speed;
        public float lifeSeconds;
        public float gravity;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class Haptics
    {
        public int hornMs;
        public int hurtMs;
        public int trapMs;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class KillCamTuning
    {
        public float slowScale;
        public float seconds;
        public float distance;
        public float height;
        public float cooldownSeconds;
        /// <summary>Enemies important enough to show; the last one of a fight always is.</summary>
        public List<UnitCategory> categories;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class FeedbackTuning
    {
        public int sampleRate;
        public List<Sound> sounds;
        public List<Effect> effects;
        /// <summary>Sounds fade out to nothing at this distance from the hero.</summary>
        public float hearingMetres;
        public Haptics haptics;
        public KillCamTuning killCam;
    }

    /// <summary>The valley that rises around every level.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SceneryTuning
    {
        /// <summary>Flat ground between the outermost thing in a level and the hillside.</summary>
        public float valleyMarginMetres;
        public float hillHeightMetres;
        public float hillSpacingMetres;
        public int treesPerHill;
        public string rockColor, earthColor, leafColor;
    }

    public enum ControlAction
    {
        Move, Sprint, Crouch, Dodge, Attack, Shoot, Special,
        Horn, OrderHold, OrderAttack, OrderFlank, OrderRetreat, Trap, OrderSquad
    }

    /// <summary>For TopCentre, x is the offset from the middle and y the distance from the top.</summary>
    public enum ScreenCorner { BottomLeft, BottomRight, TopCentre }

    /// <summary>Default place of one touch control, in 1920x1080 units from a corner.</summary>
    public sealed class ControlButton : ContentItem
    {
        public ControlAction action;
        public string textKey;
        public ScreenCorner corner;
        public float x;
        public float y;
        public float size;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ManifestFile
    {
        public string type;
        public string path;
    }

    [JsonObject(ItemRequired = Required.Always)]
    public sealed class Manifest
    {
        public int schemaVersion;
        public int contentVersion;
        public List<ManifestFile> files;
    }
}
