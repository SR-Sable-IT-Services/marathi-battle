using GanimiKava.Combat;
using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Gameplay;
using GanimiKava.Meta;
using UnityEngine;

namespace GanimiKava.Player
{
    /// <summary>Turns what happens in a level into sound, particles, vibration and the kill-cam.</summary>
    public static class LevelFeedback
    {
        public static void Listen(EventBus events, Battlefield field, Transform hero, Settings settings, KillCam killCam)
        {
            var content = field.Content;
            var feedback = content.Feedback;
            var audio = AudioDirector.Instance;

            void Sound(SoundId id, float x, float y, float z) => audio.PlayAt(id, new Vector3(x, y, z), hero.position);
            void Buzz(int milliseconds)
            {
                if (settings.haptics) Vibration.Play(milliseconds);
            }

            events.Subscribe<Swung>(e => Sound(SoundId.Swing, e.X, e.Y, e.Z));
            events.Subscribe<Shot>(e => Sound(SoundId.Arrow, e.X, e.Y, e.Z));
            events.Subscribe<HitLanded>(e =>
            {
                Sound(SoundId.Hit, e.X, e.Y, e.Z);
                Effects.Burst(feedback, EffectId.Hit, new Vector3(e.X, e.Y + 1.2f, e.Z));
                if (e.TargetUnitId == hero.name) Buzz(feedback.haptics.hurtMs);
            });
            events.Subscribe<EnemiesAlarmed>(_ => audio.Play(SoundId.Alarm));
            events.Subscribe<ReinforcementsArrived>(_ => audio.Play(SoundId.Alarm));
            events.Subscribe<AmbushSprung>(_ =>
            {
                audio.Play(SoundId.Horn);
                audio.Music(SoundId.MusicBattle);
                Buzz(feedback.haptics.hornMs);
            });
            events.Subscribe<TrapStruck>(e =>
            {
                var trap = content.Traps[e.TrapId];
                var at = new Vector3(e.X, e.Y, e.Z);
                Buzz(feedback.haptics.trapMs);
                switch (trap.type)
                {
                    case TrapType.GrassFire:
                        Sound(SoundId.Fire, e.X, e.Y, e.Z);
                        Effects.Area(feedback, EffectId.Fire, at, trap.radius, trap.durationSeconds);
                        break;
                    case TrapType.Smoke:
                        Effects.Area(feedback, EffectId.Smoke, at + Vector3.up, trap.radius, trap.durationSeconds);
                        break;
                    default:
                        Sound(SoundId.Rockfall, e.X, e.Y, e.Z);
                        Effects.Burst(feedback, EffectId.Rock, at);
                        Effects.Burst(feedback, EffectId.Dust, at);
                        break;
                }
            });
            events.Subscribe<UnitFell>(e =>
            {
                if (e.Friendly || !settings.killCam) return;
                var last = !field.Combatants.Exists(c => !c.Friendly && c.Fighter.Alive);
                if (KillCamRule.Worthy(feedback.killCam, content.Units[e.UnitId].category, last, killCam.SinceLast))
                    killCam.Show(new Vector3(e.X, e.Y, e.Z), hero.position);
            });
        }
    }
}
