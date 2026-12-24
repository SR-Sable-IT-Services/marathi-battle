using System.Collections.Generic;
using GanimiKava.Combat;
using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Gameplay;
using GanimiKava.Services;
using UnityEngine;
using UnityEngine.AI;

namespace GanimiKava.AI
{
    /// <summary>Spawns a level's convoy, passes shouts between enemies and runs the reinforcement timer.</summary>
    public sealed class EnemyDirector : MonoBehaviour
    {
        private readonly List<EnemyAgent> agents = new List<EnemyAgent>();
        private Battlefield field;
        private CharacterSpawner spawner;
        private Level level;
        private int spawned, pending, standing;

        /// <summary>Convoy enemies beaten, and the loot they carried.</summary>
        public int Defeated { get; private set; }
        public int Loot { get; private set; }
        /// <summary>Convoy enemies that walked out of the valley.</summary>
        public int Leaked { get; private set; }
        public bool ConvoyGone => pending == 0 && standing == 0;

        public AlarmClock Reinforcements { get; private set; }

        public void Init(Battlefield battlefield, CharacterSpawner characterSpawner, Level currentLevel)
        {
            field = battlefield;
            spawner = characterSpawner;
            level = currentLevel;
            Reinforcements = new AlarmClock(DifficultyScaler.ReinforcementSeconds(level.reinforcementSeconds, field.Difficulty));
            foreach (var wave in level.waves)
            {
                foreach (var group in wave.groups)
                    pending += DifficultyScaler.EnemyCount(group.count, field.Difficulty);
                Schedule(wave, true);
            }
        }

        /// <summary>True once any enemy has raised the alarm.</summary>
        public bool Alarmed => Reinforcements != null && Reinforcements.Started;

        /// <summary>The horn is heard by every enemy close enough to answer a shout.</summary>
        public void AlarmAll(Vector3 threat)
        {
            var radius = field.Content.Ai.callForHelpRadius;
            foreach (var enemy in agents)
                if (enemy.Alive && (enemy.transform.position - threat).sqrMagnitude <= radius * radius)
                    enemy.Brain.Alarm(threat.ToVec3());
            RaiseAlarm();
        }

        internal void RaiseAlarm()
        {
            if (Reinforcements.Started) return;
            Reinforcements.Start();
            field.Events.Publish(new EnemiesAlarmed());
        }

        internal void CallForHelp(EnemyAgent caller)
        {
            var radius = field.Content.Ai.callForHelpRadius;
            foreach (var other in agents)
                if (other != caller && other.Alive
                    && (other.transform.position - caller.transform.position).sqrMagnitude <= radius * radius)
                    other.Brain.Alarm(caller.Brain.LastKnown);
        }

        private void Update()
        {
            if (Reinforcements == null || !Reinforcements.Tick(Time.deltaTime)) return;
            foreach (var wave in level.reinforcements) Schedule(wave, false);
            field.Events.Publish(new ReinforcementsArrived());
        }

        internal void Fell(EnemyAgent enemy)
        {
            if (!enemy.Convoy) return;
            standing--;
            Defeated++;
            Loot += enemy.LootCarried;
        }

        internal void Left(EnemyAgent enemy)
        {
            agents.Remove(enemy);
            if (enemy.Convoy)
            {
                standing--;
                Leaked++;
            }
            Destroy(enemy.gameObject);
        }

        private async void Schedule(Wave wave, bool convoy)
        {
            try
            {
                // Game time, so a paused or slowed game delays the convoy too.
                for (var waited = 0f; waited < wave.delaySeconds; waited += Time.deltaTime)
                {
                    await System.Threading.Tasks.Task.Yield();
                    if (this == null) return;
                }

                var path = Path(wave.pathId);
                var loop = level.paths.Exists(p => p.id == wave.pathId && p.loop);
                var row = 0;
                foreach (var group in wave.groups)
                {
                    var count = DifficultyScaler.EnemyCount(group.count, field.Difficulty);
                    for (var i = 0; i < count; i++, row++)
                    {
                        if (this == null) return;
                        await Spawn(field.Content.Units[group.unitId], path, row, convoy, loop);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void Torch(Transform bearer)
        {
            var light = new GameObject("Torch").AddComponent<Light>();
            light.transform.SetParent(bearer, false);
            light.transform.localPosition = new Vector3(0.4f, 2f, 0.2f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.6f, 0.2f);
            light.range = field.Content.Ai.torchRadius;
            light.intensity = 3f;
        }

        private List<Vector3> Path(string id)
        {
            var points = new List<Vector3>();
            foreach (var path in level.paths)
            {
                if (path.id != id) continue;
                foreach (var p in path.points) points.Add(new Vector3(p[0], p[1], p[2]));
            }
            return points;
        }

        private async System.Threading.Tasks.Task Spawn(Unit unit, List<Vector3> path, int row, bool convoy, bool loop)
        {
            // Two abreast, strung out along the start of the path.
            var forward = (path[1] - path[0]).normalized;
            var across = Vector3.Cross(Vector3.up, forward);
            var position = path[0] + across * (row % 2 == 0 ? -1.2f : 1.2f) + forward * (row / 2 * 2f);
            if (NavMesh.SamplePosition(position, out var hit, 5f, NavMesh.AllAreas)) position = hit.position;

            var body = new GameObject($"{unit.id}_{spawned}");
            body.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward));

            var collider = body.AddComponent<CapsuleCollider>();
            collider.height = 1.8f;
            collider.radius = 0.4f;
            collider.center = Vector3.up * 0.9f;

            var agent = body.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.angularSpeed = 360f;
            agent.acceleration = 12f;

            var combatant = body.AddComponent<Combatant>();
            combatant.Init(field, unit, true);
            var weapons = body.AddComponent<WeaponUser>();
            weapons.Init(field, _ => true);
            var enemy = body.AddComponent<EnemyAgent>();
            enemy.Init(this, field, field.Content.Conditions[level.conditionId], path, loop, spawned % 2 == 0 ? 1f : -1f);
            enemy.Convoy = convoy;
            agents.Add(enemy);
            spawned++;
            if (convoy)
            {
                pending--;
                standing++;
            }
            if (field.Content.Conditions[level.conditionId].torchesRevealUnits) Torch(body.transform);

            var model = await spawner.SpawnAsync(unit, body.transform);
            if (model == null) return;
            combatant.SetAnimator(model);
            weapons.SetAnimator(model);
            enemy.SetAnimator(model);
        }
    }
}
