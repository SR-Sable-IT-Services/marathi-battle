using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace GanimiKava.Content
{
    /// <summary>References, text keys and value ranges. Shape and types are checked by the loader.</summary>
    public static class ContentValidator
    {
        private static readonly Regex ContentId = new Regex("^[a-z0-9]+(_[a-z0-9]+)*$");
        private static readonly Regex TextKey = new Regex("^[a-z0-9_]+(\\.[a-z0-9_]+)*$");

        private static readonly Regex AssetKeyFormat = new Regex("^[a-z0-9_]+(/[a-z0-9_]+)+$");

        public static List<string> Validate(ContentRegistry registry)
        {
            var check = new Check(registry);
            check.Run();
            return check.Errors;
        }

        private sealed class Check
        {
            public readonly List<string> Errors = new List<string>();
            private readonly ContentRegistry r;

            public Check(ContentRegistry registry) { r = registry; }

            public void Run()
            {
                Texts();
                Difficulties();
                Weapons();
                Abilities();
                Units();
                TrapsAndConditions();
                Progression();
                Chapters();
                PlayerAndControls();
                AnimationAndAssets();
                CombatRules();
                AiRules();
                AmbushRules();
                OptionRules();
                FeedbackRules();
                SceneryRules();
                foreach (var level in r.Levels.Values) LevelRules(level);
            }

            private void Texts()
            {
                foreach (var t in r.Texts.Values)
                {
                    if (!TextKey.IsMatch(t.id)) Fail($"text '{t.id}'", "id must be lowercase words joined by . or _");
                    if (string.IsNullOrWhiteSpace(t.mr)) Fail($"text '{t.id}'", "mr is empty");
                    if (string.IsNullOrWhiteSpace(t.en)) Fail($"text '{t.id}'", "en is empty");
                }
            }

            private void Difficulties()
            {
                if (r.Difficulties.Count == 0) Fail("difficulty", "no profiles");

                foreach (var d in r.Difficulties.Values)
                {
                    var at = Id("difficulty", d.id);
                    Text(at, d.nameKey);
                    Range(at, "enemyCountMultiplier", d.enemyCountMultiplier, 0.1f, 5f);
                    Range(at, "accuracyMultiplier", d.accuracyMultiplier, 0.1f, 3f);
                    Range(at, "reactionTimeMultiplier", d.reactionTimeMultiplier, 0.1f, 5f);
                    Range(at, "visionRangeMultiplier", d.visionRangeMultiplier, 0.1f, 3f);
                    Range(at, "alertSpeedMultiplier", d.alertSpeedMultiplier, 0.1f, 5f);
                    Range(at, "reinforcementTimeMultiplier", d.reinforcementTimeMultiplier, 0.1f, 5f);
                    Range(at, "damageTakenMultiplier", d.damageTakenMultiplier, 0.1f, 5f);
                    Range(at, "budgetMultiplier", d.budgetMultiplier, 0.1f, 5f);
                    Range(at, "aimAssist", d.aimAssist, 0f, 1f);
                    Range(at, "honsMultiplier", d.honsMultiplier, 0.1f, 10f);

                    var seen = new HashSet<string> { d.id };
                    for (var next = d.unlockAfter; next != null;)
                    {
                        if (!r.Difficulties.TryGetValue(next, out var previous)) { Fail(at, $"unknown unlockAfter '{next}'"); break; }
                        if (!seen.Add(next)) { Fail(at, "unlockAfter forms a loop"); break; }
                        next = previous.unlockAfter;
                    }
                }
            }

            private void Weapons()
            {
                foreach (var w in r.Weapons.Values)
                {
                    var at = Id("weapon", w.id);
                    Text(at, w.nameKey);
                    Asset(at, w.assetKey);
                    Range(at, "damage", w.damage, 0f, 1000f);
                    Range(at, "range", w.range, 0.5f, 100f);
                    Range(at, "cooldown", w.cooldown, 0.05f, 30f);
                    Range(at, "staminaCost", w.staminaCost, 0f, 100f);
                    Range(at, "comboHits", w.comboHits, 1, 6);
                    if (w.type != WeaponType.Melee)
                    {
                        Range(at, "projectileSpeed", w.projectileSpeed, 1f, 200f);
                        Range(at, "ammo", w.ammo, 1, 999);
                    }
                }
            }

            private void Abilities()
            {
                foreach (var a in r.Abilities.Values)
                {
                    var at = Id("ability", a.id);
                    Text(at, a.nameKey);
                    Text(at, a.descriptionKey);
                    Range(at, "cooldown", a.cooldown, 1f, 600f);
                    Parameter(at, a, "durationSeconds", 0.5f, 120f);
                    if (a.effect == AbilityEffect.Rally)
                    {
                        Parameter(at, a, "radius", 1f, 100f);
                        Parameter(at, a, "damageMultiplier", 1f, 5f);
                    }
                    else Parameter(at, a, "damageTakenMultiplier", 0f, 1f);
                }
            }

            private void Units()
            {
                foreach (var u in r.Units.Values)
                {
                    var at = Id("unit", u.id);
                    Text(at, u.nameKey);
                    Asset(at, u.assetKey);
                    Asset(at, u.animationSetKey);
                    foreach (var weaponId in u.weaponIds) Ref(at, "weapon", weaponId, r.Weapons);
                    Range(at, "stats.health", u.stats.health, 1f, 100000f);
                    Range(at, "stats.speed", u.stats.speed, 0f, 20f);
                    Range(at, "stats.damage", u.stats.damage, 0f, 10f);
                    Range(at, "stats.range", u.stats.range, 0.1f, 10f);
                    Range(at, "stats.stamina", u.stats.stamina, 0f, 1000f);
                    Range(at, "loot", u.loot, 0, 10000);
                    if (u.abilityId != null) Ref(at, "ability", u.abilityId, r.Abilities);
                    if (u.upgradeCurveId != null) Ref(at, "upgrade curve", u.upgradeCurveId, r.UpgradeCurves);

                    if (u.role == UnitRole.Hero && !u.weaponIds.Any(id => id != null && r.Weapons.TryGetValue(id, out var w) && w.type == WeaponType.Melee))
                        Fail(at, "heroes need a melee weapon");

                    if (u.role == UnitRole.Enemy)
                    {
                        if (u.perception == null) { Fail(at, "enemies need perception"); continue; }
                        Range(at, "perception.visionRange", u.perception.visionRange, 1f, 100f);
                        Range(at, "perception.visionAngle", u.perception.visionAngle, 10f, 360f);
                        Range(at, "perception.reactionSeconds", u.perception.reactionSeconds, 0.05f, 10f);
                        Range(at, "perception.accuracy", u.perception.accuracy, 0f, 1f);
                        Ref(at, "behavior", u.behaviorId, r.Behaviors);
                        continue;
                    }

                    if (u.unlock == null) Fail(at, "heroes and squads need an unlock rule");
                    else Unlock(at, u.unlock);

                    if (u.role == UnitRole.Squad)
                    {
                        Range(at, "planCost", u.planCost, 1, 10000);
                        Range(at, "squadSize", u.squadSize, 1, 20);
                    }
                }
            }

            private void Unlock(string at, UnlockRule rule)
            {
                switch (rule.type)
                {
                    case UnlockType.LevelClear: Ref(at, "unlock level", rule.targetId, r.Levels); break;
                    case UnlockType.Rank: Ref(at, "unlock rank", rule.targetId, r.Ranks); break;
                    case UnlockType.Purchase: Range(at, "unlock.costHons", rule.costHons, 1, 1000000); break;
                }
            }

            private void TrapsAndConditions()
            {
                foreach (var t in r.Traps.Values)
                {
                    var at = Id("trap", t.id);
                    Text(at, t.nameKey);
                    Asset(at, t.assetKey);
                    Range(at, "planCost", t.planCost, 1, 10000);
                    Range(at, "damage", t.damage, 0f, 10000f);
                    Range(at, "radius", t.radius, 0.5f, 50f);
                    Range(at, "durationSeconds", t.durationSeconds, 0f, 120f);
                    Range(at, "delaySeconds", t.delaySeconds, 0f, 10f);
                    Range(at, "knockbackMetres", t.knockbackMetres, 0f, 15f);
                    if (t.type == TrapType.GrassFire || t.type == TrapType.Smoke)
                        Range(at, "durationSeconds", t.durationSeconds, 1f, 120f);
                }

                foreach (var c in r.Conditions.Values)
                {
                    var at = Id("condition", c.id);
                    Text(at, c.nameKey);
                    Asset(at, c.environmentAssetKey);
                    Range(at, "visionRangeMultiplier", c.visionRangeMultiplier, 0.1f, 2f);
                    Range(at, "moveSpeedMultiplier", c.moveSpeedMultiplier, 0.1f, 2f);
                    Range(at, "sunIntensity", c.sunIntensity, 0f, 8f);
                    Range(at, "fogDensity", c.fogDensity, 0f, 0.5f);
                    foreach (var colour in new[] { c.sunColor, c.ambientColor, c.fogColor })
                        if (!IsColour(colour)) Fail(at, $"'{colour}' is not a #rrggbb colour");
                }
            }

            private void Progression()
            {
                foreach (var curve in r.UpgradeCurves.Values)
                {
                    var at = Id("upgrade curve", curve.id);
                    if (curve.levels.Count == 0) Fail(at, "no levels");
                    foreach (var level in curve.levels)
                    {
                        Range(at, "costHons", level.costHons, 1, 1000000);
                        Range(at, "healthMultiplier", level.healthMultiplier, 1f, 5f);
                        Range(at, "damageMultiplier", level.damageMultiplier, 1f, 5f);
                        Range(at, "staminaMultiplier", level.staminaMultiplier, 1f, 5f);
                    }
                }

                foreach (var rank in r.Ranks.Values)
                {
                    var at = Id("rank", rank.id);
                    Text(at, rank.nameKey);
                    Range(at, "xpRequired", rank.xpRequired, 0, 10000000);
                }

                if (r.Ranks.Count > 0 && r.Ranks.Values.All(x => x.xpRequired != 0)) Fail("ranks", "one rank must need 0 xp");
                if (r.Ranks.Values.Select(x => x.xpRequired).Distinct().Count() != r.Ranks.Count) Fail("ranks", "two ranks need the same xp");

                foreach (var a in r.Achievements.Values)
                {
                    var at = Id("achievement", a.id);
                    Text(at, a.nameKey);
                    Text(at, a.descriptionKey);
                    Range(at, "target", a.target, 1, 1000000);
                    Range(at, "rewardHons", a.rewardHons, 0, 1000000);
                }

                if (r.Economy == null) Fail("economy", "missing");
                else
                {
                    Range("economy", "startingHons", r.Economy.startingHons, 0, 1000000);
                    Range("economy", "honsPerStar", r.Economy.honsPerStar, 0, 100000);
                    Range("economy", "honsPerLootPoint", r.Economy.honsPerLootPoint, 0f, 1000f);
                    Range("economy", "xpPerStar", r.Economy.xpPerStar, 0, 100000);
                }

                if (r.Daily == null) Fail("daily", "missing");
                else
                {
                    if (r.Daily.levelPool.Count == 0) Fail("daily", "levelPool is empty");
                    foreach (var id in r.Daily.levelPool) Ref("daily", "level", id, r.Levels);
                    Range("daily", "rewardHons", r.Daily.rewardHons, 0, 1000000);
                    foreach (var bonus in r.Daily.streakBonusHons) Range("daily", "streakBonusHons", bonus, 0, 1000000);
                    if (r.Daily.conditionIds.Count == 0) Fail("daily", "conditionIds is empty");
                    foreach (var id in r.Daily.conditionIds) Ref("daily", "condition", id, r.Conditions);
                    if (r.Daily.enemyMultipliers.Count == 0) Fail("daily", "enemyMultipliers is empty");
                    foreach (var m in r.Daily.enemyMultipliers) Range("daily", "enemyMultipliers", m, 0.5f, 3f);
                }

                foreach (var trap in r.Traps.Values)
                {
                    if (trap.upgradeCurveId != null) Ref($"trap '{trap.id}'", "upgrade curve", trap.upgradeCurveId, r.UpgradeCurves);
                }
            }

            private void Parameter(string at, Ability ability, string name, float min, float max)
            {
                if (ability.parameters.TryGetValue(name, out var value)) Range(at, name, value, min, max);
                else Fail(at, $"missing parameter '{name}'");
            }

            private void CombatRules()
            {
                var c = r.Combat;
                if (c == null) { Fail("combat", "missing"); return; }
                Range("combat", "meleeArcDegrees", c.meleeArcDegrees, 10f, 360f);
                Range("combat", "hitAtFraction", c.hitAtFraction, 0.05f, 0.95f);
                Range("combat", "comboWindowSeconds", c.comboWindowSeconds, 0f, 2f);
                Range("combat", "comboDamageStep", c.comboDamageStep, 0f, 2f);
                Range("combat", "finisherRecoverySeconds", c.finisherRecoverySeconds, 0f, 3f);
                Range("combat", "attackMoveMultiplier", c.attackMoveMultiplier, 0f, 1f);
                Range("combat", "hitStunSeconds", c.hitStunSeconds, 0f, 2f);
                Range("combat", "knockbackMetres", c.knockbackMetres, 0f, 10f);
                Range("combat", "finisherKnockbackMetres", c.finisherKnockbackMetres, 0f, 10f);
                Range("combat", "knockbackSeconds", c.knockbackSeconds, 0.02f, 2f);
                Range("combat", "aimAssistDegrees", c.aimAssistDegrees, 0f, 45f);
                Range("combat", "meleeAssistDegrees", c.meleeAssistDegrees, 0f, 180f);
                Range("combat", "meleeAssistRangeMultiplier", c.meleeAssistRangeMultiplier, 1f, 5f);
                Range("combat", "projectileRadius", c.projectileRadius, 0.01f, 1f);
                Range("combat", "projectileGravity", c.projectileGravity, 0f, 30f);
                Range("combat", "projectileLifetimeSeconds", c.projectileLifetimeSeconds, 0.5f, 20f);
                Range("combat", "resultDelaySeconds", c.resultDelaySeconds, 0f, 15f);
            }

            private void AiRules()
            {
                foreach (var behavior in r.Behaviors.Values) Id("behavior", behavior.id);

                var a = r.Ai;
                if (a == null) { Fail("ai", "missing"); return; }
                Range("ai", "suspiciousAt", a.suspiciousAt, 0.05f, 0.95f);
                Range("ai", "awarenessDecayPerSecond", a.awarenessDecayPerSecond, 0.01f, 5f);
                Range("ai", "distanceFalloff", a.distanceFalloff, 0f, 0.95f);
                Range("ai", "closeSenseRadius", a.closeSenseRadius, 0f, 10f);
                Range("ai", "hiddenSightMultiplier", a.hiddenSightMultiplier, 0f, 1f);
                Range("ai", "torchRadius", a.torchRadius, 0f, 50f);
                Range("ai", "eyeHeight", a.eyeHeight, 0.5f, 4f);
                Range("ai", "noiseSprint", a.noiseSprint, 0f, 100f);
                Range("ai", "noiseWalk", a.noiseWalk, 0f, 100f);
                Range("ai", "noiseCrouch", a.noiseCrouch, 0f, 100f);
                Range("ai", "noiseAttack", a.noiseAttack, 0f, 100f);
                Range("ai", "noiseImpact", a.noiseImpact, 0f, 100f);
                Range("ai", "loseSightSeconds", a.loseSightSeconds, 0.5f, 60f);
                Range("ai", "searchSeconds", a.searchSeconds, 1f, 120f);
                Range("ai", "searchRadius", a.searchRadius, 1f, 30f);
                Range("ai", "callForHelpRadius", a.callForHelpRadius, 0f, 200f);
                Range("ai", "callDelaySeconds", a.callDelaySeconds, 0f, 10f);
                Range("ai", "flankMetres", a.flankMetres, 0f, 30f);
                Range("ai", "fireFearRadius", a.fireFearRadius, 1f, 50f);
                Range("ai", "fleeMetres", a.fleeMetres, 3f, 100f);
                Range("ai", "rangedRangeFraction", a.rangedRangeFraction, 0.1f, 1f);
                Range("ai", "maxSpreadDegrees", a.maxSpreadDegrees, 0f, 45f);
                Range("ai", "patrolSpeedFraction", a.patrolSpeedFraction, 0.1f, 1f);
                Range("ai", "searchSpeedFraction", a.searchSpeedFraction, 0.1f, 1.5f);
                Range("ai", "arriveMetres", a.arriveMetres, 0.3f, 5f);
                Range("ai", "attackPauseSeconds", a.attackPauseSeconds, 0f, 10f);
                Range("ai", "senseSeconds", a.senseSeconds, 0f, 1f);
            }

            private void AmbushRules()
            {
                var a = r.Ambush;
                if (a == null) { Fail("ambush", "missing"); return; }
                Range("ambush", "slowScale", a.slowScale, 0.05f, 1f);
                Range("ambush", "slowSeconds", a.slowSeconds, 0f, 10f);
                Range("ambush", "slowEaseSeconds", a.slowEaseSeconds, 0f, 5f);
                Range("ambush", "surpriseStunSeconds", a.surpriseStunSeconds, 0f, 10f);
                Range("ambush", "punchFieldOfView", a.punchFieldOfView, -30f, 30f);
                Range("ambush", "punchSeconds", a.punchSeconds, 0.05f, 5f);
                Range("ambush", "shakeMetres", a.shakeMetres, 0f, 2f);
                Range("ambush", "squadEngageRadius", a.squadEngageRadius, 5f, 200f);
                Range("ambush", "squadDefendRadius", a.squadDefendRadius, 1f, 30f);
                Range("ambush", "squadFlankMetres", a.squadFlankMetres, 2f, 40f);
                Range("ambush", "squadSpacing", a.squadSpacing, 0.6f, 5f);
                Range("ambush", "escapeWaitSeconds", a.escapeWaitSeconds, 0f, 120f);
                Range("ambush", "escapeGraceSeconds", a.escapeGraceSeconds, 0f, 600f);
            }

            private void OptionRules()
            {
                var o = r.Options;
                if (o == null) { Fail("options", "missing"); return; }
                Range("options", "sensitivityMin", o.sensitivityMin, 0.1f, 1f);
                Range("options", "sensitivityMax", o.sensitivityMax, 1f, 5f);
                Range("options", "sensitivityStep", o.sensitivityStep, 0.05f, 1f);
                Range("options", "volumeStep", o.volumeStep, 0.05f, 0.5f);
                Range("options", "controlScaleMin", o.controlScaleMin, 0.5f, 1f);
                Range("options", "controlScaleMax", o.controlScaleMax, 1f, 2.5f);
                Range("options", "controlScaleStep", o.controlScaleStep, 0.05f, 0.5f);
                if (o.frameRates.Count == 0) Fail("options", "needs a frame rate");
                foreach (var rate in o.frameRates) Range("options", "frameRate", rate, 30, 120);
                if (o.graphics.Count == 0) Fail("options", "needs a graphics preset");
                if (o.graphics.Select(g => g.id).Distinct().Count() != o.graphics.Count) Fail("options", "graphics ids repeat");
                foreach (var g in o.graphics)
                {
                    var at = Id("graphics", g.id);
                    Text(at, g.nameKey);
                    Range(at, "renderScale", g.renderScale, 0.5f, 1f);
                    Range(at, "shadowDistance", g.shadowDistance, 0f, 200f);
                    if (g.msaa != 1 && g.msaa != 2 && g.msaa != 4 && g.msaa != 8) Fail(at, "msaa must be 1, 2, 4 or 8");
                }
            }

            public static string SnakeCase(string name) =>
                Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", "_").ToLowerInvariant();

            private void FeedbackRules()
            {
                var f = r.Feedback;
                if (f == null) { Fail("feedback", "missing"); return; }
                Range("feedback", "sampleRate", f.sampleRate, 8000, 48000);
                Range("feedback", "hearingMetres", f.hearingMetres, 5f, 500f);

                foreach (SoundId id in System.Enum.GetValues(typeof(SoundId)))
                    if (f.sounds.Count(s => s.id == SnakeCase(id.ToString())) != 1) Fail("feedback", $"need exactly one '{SnakeCase(id.ToString())}' sound");
                foreach (var s in f.sounds)
                {
                    var at = Id("sound", s.id);
                    Range(at, "seconds", s.seconds, 0.02f, 30f);
                    Range(at, "startHz", s.startHz, 20f, 4000f);
                    Range(at, "endHz", s.endHz, 20f, 4000f);
                    Range(at, "noise", s.noise, 0f, 1f);
                    Range(at, "attackSeconds", s.attackSeconds, 0f, 5f);
                    Range(at, "decay", s.decay, 0f, 100f);
                    Range(at, "volume", s.volume, 0f, 1f);
                    foreach (var beat in s.beats) Range(at, "beat", beat, 0f, s.seconds);
                }

                foreach (EffectId id in System.Enum.GetValues(typeof(EffectId)))
                    if (f.effects.Count(e => e.id == id) != 1) Fail("feedback", $"need exactly one '{id}' effect");
                foreach (var e in f.effects)
                {
                    var at = $"effect '{e.id}'";
                    if (!IsColour(e.color)) Fail(at, $"'{e.color}' is not a #rrggbb colour");
                    Range(at, "count", e.count, 1, 2000);
                    Range(at, "size", e.size, 0.01f, 10f);
                    Range(at, "speed", e.speed, 0f, 50f);
                    Range(at, "lifeSeconds", e.lifeSeconds, 0.05f, 10f);
                    Range(at, "gravity", e.gravity, -5f, 5f);
                }

                Range("feedback", "hornMs", f.haptics.hornMs, 0, 2000);
                Range("feedback", "hurtMs", f.haptics.hurtMs, 0, 2000);
                Range("feedback", "trapMs", f.haptics.trapMs, 0, 2000);
                var k = f.killCam;
                Range("killCam", "slowScale", k.slowScale, 0.05f, 1f);
                Range("killCam", "seconds", k.seconds, 0.2f, 10f);
                Range("killCam", "distance", k.distance, 1f, 30f);
                Range("killCam", "height", k.height, 0.5f, 20f);
                Range("killCam", "cooldownSeconds", k.cooldownSeconds, 0f, 600f);
            }

            private void SceneryRules()
            {
                var s = r.Scenery;
                if (s == null) { Fail("scenery", "missing"); return; }
                Range("scenery", "valleyMarginMetres", s.valleyMarginMetres, 2f, 60f);
                Range("scenery", "hillHeightMetres", s.hillHeightMetres, 1f, 40f);
                Range("scenery", "hillSpacingMetres", s.hillSpacingMetres, 3f, 30f);
                Range("scenery", "treesPerHill", s.treesPerHill, 0, 10);
                foreach (var colour in new[] { s.rockColor, s.earthColor, s.leafColor })
                    if (!IsColour(colour)) Fail("scenery", $"'{colour}' is not a #rrggbb colour");
            }

            private static bool IsColour(string value) =>
                value != null && value.Length == 7 && value[0] == '#' && value.Skip(1).All(System.Uri.IsHexDigit);

            private void AnimationAndAssets()
            {
                var a = r.Animation;
                if (a == null) Fail("animation", "missing");
                else
                {
                    Range("animation", "walkBlend", a.walkBlend, 0.05f, 1f);
                    Range("animation", "runBlend", a.runBlend, a.walkBlend + 0.01f, 3f);
                    Range("animation", "sprintBlend", a.sprintBlend, a.runBlend + 0.01f, 5f);
                    Range("animation", "crouchWalkBlend", a.crouchWalkBlend, 0.05f, 2f);
                    Range("animation", "transitionSeconds", a.transitionSeconds, 0f, 1f);
                    Range("animation", "dampSeconds", a.dampSeconds, 0f, 1f);
                    var f = a.figure;
                    foreach (var colour in new[] { f.heroColor, f.squadColor, f.enemyColor, f.skinColor, f.metalColor,
                                 f.woodColor, f.mountColor, f.elephantColor })
                        if (!IsColour(colour)) Fail("animation", $"'{colour}' is not a #rrggbb colour");
                    Range("figure", "strideMetres", f.strideMetres, 0.2f, 10f);
                    Range("figure", "legSwingDegrees", f.legSwingDegrees, 0f, 80f);
                    Range("figure", "armSwingDegrees", f.armSwingDegrees, 0f, 80f);
                    Range("figure", "crouchDrop", f.crouchDrop, 0f, 0.6f);
                    foreach (var seconds in new[] { f.attackSeconds, f.shootSeconds, f.hitSeconds, f.dodgeSeconds, f.fallSeconds })
                        Range("figure", "seconds", seconds, 0.05f, 5f);
                }

                foreach (var group in AssetKeys.Collect(r).GroupBy(x => x.Key))
                    if (group.Count() > 1) Fail($"asset key '{group.Key}'", "used for two different kinds of asset");
            }

            private void PlayerAndControls()
            {
                var p = r.Player;
                if (p == null) Fail("player", "missing");
                else
                {
                    Range("player", "sprintMultiplier", p.sprintMultiplier, 1f, 3f);
                    Range("player", "crouchMultiplier", p.crouchMultiplier, 0.1f, 1f);
                    Range("player", "turnDegreesPerSecond", p.turnDegreesPerSecond, 90f, 3600f);
                    Range("player", "sprintStaminaPerSecond", p.sprintStaminaPerSecond, 0f, 200f);
                    Range("player", "staminaRegenPerSecond", p.staminaRegenPerSecond, 1f, 500f);
                    Range("player", "staminaRegenDelaySeconds", p.staminaRegenDelaySeconds, 0f, 10f);
                    Range("player", "minStaminaToSprint", p.minStaminaToSprint, 0f, 100f);
                    Range("player", "dodgeStaminaCost", p.dodgeStaminaCost, 0f, 100f);
                    Range("player", "dodgeDistance", p.dodgeDistance, 0.5f, 10f);
                    Range("player", "dodgeSeconds", p.dodgeSeconds, 0.1f, 2f);
                    Range("player", "dodgeCooldownSeconds", p.dodgeCooldownSeconds, 0f, 5f);
                    Range("player", "movingConcealmentMultiplier", p.movingConcealmentMultiplier, 0f, 1f);
                    Range("player", "gravity", p.gravity, 1f, 100f);
                    Range("player", "standingHeight", p.standingHeight, 1f, 3f);
                    Range("player", "crouchingHeight", p.crouchingHeight, 0.5f, p.standingHeight);
                    Range("player", "bodyRadius", p.bodyRadius, 0.1f, 1f);
                    Range("player", "joystickDeadZone", p.joystickDeadZone, 0f, 0.9f);
                }

                var c = r.Camera;
                if (c == null) Fail("camera", "missing");
                else
                {
                    Range("camera", "distance", c.distance, 1f, 20f);
                    Range("camera", "overheadHeight", c.overheadHeight, 10f, 200f);
                    Range("camera", "overheadPitch", c.overheadPitch, 30f, 90f);
                    Range("camera", "panMetresPerPixel", c.panMetresPerPixel, 0.01f, 1f);
                    Range("camera", "shoulderOffset", c.shoulderOffset, -3f, 3f);
                    Range("camera", "armLength", c.armLength, 0f, 3f);
                    Range("camera", "pivotHeight", c.pivotHeight, 0.3f, 4f);
                    Range("camera", "crouchPivotHeight", c.crouchPivotHeight, 0.3f, 4f);
                    Range("camera", "fieldOfView", c.fieldOfView, 30f, 100f);
                    Range("camera", "yawDegreesPerPixel", c.yawDegreesPerPixel, 0.01f, 2f);
                    Range("camera", "pitchDegreesPerPixel", c.pitchDegreesPerPixel, 0.01f, 2f);
                    Range("camera", "minPitch", c.minPitch, -80f, 0f);
                    Range("camera", "maxPitch", c.maxPitch, 0f, 80f);
                    Range("camera", "damping", c.damping, 0f, 2f);
                    Range("camera", "collisionRadius", c.collisionRadius, 0.01f, 1f);
                }

                foreach (var button in r.Controls.Values)
                {
                    var at = Id("control", button.id);
                    Text(at, button.textKey);
                    var minX = button.corner == ScreenCorner.TopCentre ? -900f : 0f;
                    Range(at, "x", button.x, minX, 1500f);
                    Range(at, "y", button.y, 0f, 900f);
                    Range(at, "size", button.size, 80f, 600f);
                }

                foreach (ControlAction action in System.Enum.GetValues(typeof(ControlAction)))
                    if (r.Controls.Values.Count(b => b.action == action) != 1) Fail("controls", $"need exactly one '{action}' control");
            }

            private void Chapters()
            {
                foreach (var chapter in r.Chapters.Values)
                {
                    var at = Id("chapter", chapter.id);
                    Text(at, chapter.nameKey);
                    foreach (var levelId in chapter.levelIds)
                    {
                        Ref(at, "level", levelId, r.Levels);
                        if (r.Levels.TryGetValue(levelId, out var level) && level.chapterId != chapter.id)
                            Fail(at, $"level '{levelId}' says it belongs to '{level.chapterId}'");
                    }
                }
            }

            private void LevelRules(Level level)
            {
                var at = Id("level", level.id);
                Ref(at, "chapter", level.chapterId, r.Chapters);
                if (r.Chapters.TryGetValue(level.chapterId, out var chapter) && !chapter.levelIds.Contains(level.id))
                    Fail(at, $"not listed in chapter '{chapter.id}'");
                Text(at, level.nameKey);
                Text(at, level.storyKey);
                Ref(at, "condition", level.conditionId, r.Conditions);
                foreach (var id in level.heroIds) UnitOfRole(at, id, UnitRole.Hero);
                foreach (var id in level.squadIds) UnitOfRole(at, id, UnitRole.Squad);
                foreach (var id in level.trapIds) Ref(at, "trap", id, r.Traps);
                Range(at, "planBudget", level.planBudget, 0, 100000);
                Range(at, "winEnemyLosses", level.winEnemyLosses, 0f, 1f);
                Range(at, "reinforcementSeconds", level.reinforcementSeconds, 10f, 1800f);
                Position(at, "heroSpawn", level.heroSpawn.position);
                Range(at, "reward.hons", level.reward.hons, 0, 1000000);
                Range(at, "reward.xp", level.reward.xp, 0, 1000000);

                NotEmpty(at, "heroIds", level.heroIds);
                NotEmpty(at, "paths", level.paths);
                NotEmpty(at, "waves", level.waves);
                NotEmpty(at, "escapeZones", level.escapeZones);

                foreach (var piece in level.terrain)
                {
                    Asset(at, piece.assetKey);
                    Position(at, "terrain", piece.position);
                    Range(at, "terrain.scale", piece.scale, 0.01f, 1000f);
                }

                var pathIds = new HashSet<string>();
                foreach (var path in level.paths)
                {
                    if (!pathIds.Add(path.id)) Fail(at, $"duplicate path '{path.id}'");
                    if (path.points.Count < 2) Fail(at, $"path '{path.id}' needs at least 2 points");
                    foreach (var point in path.points) Position(at, $"path '{path.id}'", point);
                }

                if (level.mode == LevelMode.HoldPass) Range(at, "holdSeconds", level.holdSeconds, 10f, 1800f);

                var spotIds = new HashSet<string>();
                foreach (var spot in level.trapSpots)
                {
                    if (!spotIds.Add(spot.id)) Fail(at, $"duplicate trap spot '{spot.id}'");
                    Position(at, $"trap spot '{spot.id}'", spot.position);
                    NotEmpty(at, "trapSpot.allowedTypes", spot.allowedTypes);
                }

                foreach (var id in level.trapIds)
                    if (id != null && r.Traps.TryGetValue(id, out var trap) && !level.trapSpots.Any(s => s.allowedTypes.Contains(trap.type)))
                        Fail(at, $"trap '{id}' has no trap spot to go in");

                var coverIds = new HashSet<string>();
                foreach (var spot in level.coverSpots)
                {
                    if (!coverIds.Add(spot.id)) Fail(at, $"duplicate cover spot '{spot.id}'");
                    Position(at, $"cover '{spot.id}'", spot.position);
                    Range(at, "cover.radius", spot.radius, 0.5f, 30f);
                    Range(at, "cover.concealment", spot.concealment, 0f, 1f);
                }

                foreach (var wave in level.waves.Concat(level.reinforcements))
                {
                    Range(at, "wave.delaySeconds", wave.delaySeconds, 0f, 600f);
                    if (!pathIds.Contains(wave.pathId)) Fail(at, $"wave uses unknown path '{wave.pathId}'");
                    NotEmpty(at, "wave.groups", wave.groups);
                    foreach (var group in wave.groups)
                    {
                        UnitOfRole(at, group.unitId, UnitRole.Enemy);
                        Range(at, "wave count", group.count, 1, 100);
                    }
                }

                foreach (var zone in level.escapeZones)
                {
                    Position(at, "escape zone", zone.position);
                    Range(at, "escape.radius", zone.radius, 1f, 100f);
                }

                var stepIds = new HashSet<string>();
                foreach (var step in level.tutorial)
                {
                    if (!stepIds.Add(step.id)) Fail(at, $"duplicate tutorial step '{step.id}'");
                    Text(at, step.textKey);
                }

                if (level.starGoals.Count != 3) Fail(at, "needs exactly 3 starGoals");
                if (level.starGoals.Select(g => g.type).Distinct().Count() != level.starGoals.Count) Fail(at, "starGoals repeat a type");
                foreach (var goal in level.starGoals) Range(at, "starGoal.threshold", goal.threshold, 0f, 1f);
            }

            private void UnitOfRole(string at, string id, UnitRole role)
            {
                Ref(at, "unit", id, r.Units);
                if (id != null && r.Units.TryGetValue(id, out var unit) && unit.role != role)
                    Fail(at, $"unit '{id}' is not a {role}");
            }

            private string Id(string kind, string id)
            {
                var at = $"{kind} '{id}'";
                if (!ContentId.IsMatch(id)) Fail(at, "id must be lowercase snake_case");
                return at;
            }

            private void Text(string at, string key)
            {
                if (key == null || !r.Texts.ContainsKey(key)) Fail(at, $"missing text '{key}'");
            }

            private void Asset(string at, string key)
            {
                // Keys double as file paths when real art replaces a placeholder.
                if (key == null || !AssetKeyFormat.IsMatch(key)) Fail(at, $"asset key '{key}' must look like folder/name");
            }

            private void Ref<T>(string at, string kind, string id, Dictionary<string, T> target)
            {
                if (id == null || !target.ContainsKey(id)) Fail(at, $"unknown {kind} '{id}'");
            }

            private void Range(string at, string field, float value, float min, float max)
            {
                // Written this way so NaN fails too.
                if (!(value >= min && value <= max)) Fail(at, $"{field} = {value} is outside {min}..{max}");
            }

            private void Position(string at, string field, float[] value)
            {
                if (value == null || value.Length != 3) { Fail(at, $"{field} position must be [x, y, z]"); return; }
                foreach (var v in value) Range(at, field, v, -10000f, 10000f);
            }

            private void NotEmpty<T>(string at, string field, List<T> list)
            {
                if (list.Count == 0) Fail(at, $"{field} is empty");
            }

            private void Fail(string at, string message) => Errors.Add($"{at}: {message}");
        }
    }
}
