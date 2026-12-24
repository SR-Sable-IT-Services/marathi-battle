using System.Collections.Generic;
using GanimiKava.AI;
using GanimiKava.Combat;
using GanimiKava.Core;
using GanimiKava.Gameplay;
using GanimiKava.UI;
using UnityEngine;

namespace GanimiKava.Player
{
    /// <summary>The horn, orders and traps: the player's command of the ambush.</summary>
    public sealed class AmbushDirector : MonoBehaviour
    {
        private Battlefield field;
        private PlayerInputState input;
        private Transform hero;
        private HeroCamera view;
        private SquadCommander squads;
        private EnemyDirector enemies;
        private Hud hud;
        private IReadOnlyList<TrapDevice> traps;
        private SlowMotion slow;
        private Punch punch;

        public Ambush Ambush { get; } = new Ambush();
        /// <summary>Set by the kill-cam, so that only this script writes the game speed.</summary>
        public System.Func<float> ExtraSlow;

        public void Init(Battlefield battlefield, PlayerInputState inputState, Transform heroTransform, HeroCamera camera,
            SquadCommander squadCommander, EnemyDirector enemyDirector, IReadOnlyList<TrapDevice> placedTraps, Hud display)
        {
            field = battlefield;
            input = inputState;
            hero = heroTransform;
            view = camera;
            squads = squadCommander;
            enemies = enemyDirector;
            traps = placedTraps;
            hud = display;
            slow = new SlowMotion(field.Content.Ambush);
            punch = new Punch(field.Content.Ambush.punchSeconds);
            squads.Discovered = Spring;
            field.Events.Subscribe<EnemiesAlarmed>(OnAlarm);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            field?.Events.Unsubscribe<EnemiesAlarmed>(OnAlarm);
        }

        // Being seen starts the fight whether the player likes it or not.
        private void OnAlarm(EnemiesAlarmed _) => Spring();

        /// <summary>Begins the ambush. Caught unaware, the enemy stands stunned for a moment.</summary>
        public void Spring()
        {
            if (!Ambush.Spring(enemies.Alarmed)) return;

            var tuning = field.Content.Ambush;
            if (Ambush.Surprise)
            {
                foreach (var other in field.Combatants)
                    if (!other.Friendly) other.Fighter.Stun(tuning.surpriseStunSeconds);
                slow.Start();
                punch.Start();
                hud.Shout("hud.surprise");
                enemies.AlarmAll(hero.position);
            }
            else hud.Shout("hud.ambush");

            if (squads.Order == SquadOrder.Hold) squads.Order = SquadOrder.Attack;
            field.Events.Publish(new AmbushSprung(Ambush.Surprise));
        }

        private void Update()
        {
            if (input.HornPressed)
            {
                if (squads.Order == SquadOrder.Retreat) squads.Order = SquadOrder.Attack;
                Spring();
            }
            if (input.Order.HasValue) squads.Order = input.Order.Value;
            if (input.TrapPressed) PullTrap();

            Time.timeScale = Mathf.Min(slow.Tick(Time.unscaledDeltaTime), ExtraSlow?.Invoke() ?? 1f);
            var kick = punch.Tick(Time.unscaledDeltaTime);
            var tuning = field.Content.Ambush;
            view.Kick(tuning.punchFieldOfView * kick, Random.insideUnitSphere * (tuning.shakeMetres * kick));
        }

        private void PullTrap()
        {
            var places = new List<Vec3>();
            var radii = new List<float>();
            var ready = new List<bool>();
            foreach (var trap in traps)
            {
                places.Add(trap.transform.position.ToVec3());
                radii.Add(trap.Trap.radius);
                ready.Add(trap.Ready);
            }

            var targets = new List<Vec3>();
            foreach (var other in field.Combatants)
                if (!other.Friendly && other.Fighter.Alive) targets.Add(other.transform.position.ToVec3());

            var index = TrapTimer.Choose(places, radii, ready, targets, hero.position.ToVec3());
            if (index < 0) return;
            // A sprung trap gives the ambush away.
            Spring();
            traps[index].Pull();
        }
    }
}
