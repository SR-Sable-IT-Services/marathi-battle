using System.Collections.Generic;
using GanimiKava.Combat;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using GanimiKava.Services;
using UnityEngine;
using UnityEngine.AI;

namespace GanimiKava.AI
{
    /// <summary>Places the level's squads in cover and passes orders to them.</summary>
    public sealed class SquadCommander : MonoBehaviour
    {
        private Battlefield field;
        private Level level;

        public Ambush Ambush { get; private set; }
        public SquadOrder Order;
        /// <summary>A hidden fighter was hit before the horn.</summary>
        public System.Action Discovered;

        public async System.Threading.Tasks.Task Init(Battlefield battlefield, CharacterSpawner spawner, Level currentLevel,
            Ambush ambush)
        {
            field = battlefield;
            level = currentLevel;
            Ambush = ambush;

            // One squad to each cover spot, in order. Choosing the spots is the Plan phase (step 8).
            for (var i = 0; i < level.squadIds.Count && i < level.coverSpots.Count; i++)
            {
                var unit = field.Content.Units[level.squadIds[i]];
                var spot = level.coverSpots[i];
                for (var n = 0; n < unit.squadSize; n++)
                {
                    if (this == null) return;
                    await Spawn(spawner, unit, spot, n, i % 2 == 0 ? 1f : -1f);
                }
            }
        }

        public Vector3 EscapeFor(Vector3 from)
        {
            var best = from;
            var nearest = float.MaxValue;
            foreach (var zone in level.escapeZones)
            {
                var point = new Vector3(zone.position[0], zone.position[1], zone.position[2]);
                var distance = (point - from).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                best = point;
            }
            return best;
        }

        private async System.Threading.Tasks.Task Spawn(CharacterSpawner spawner, Unit unit, CoverSpot spot, int n, float side)
        {
            var offset = (n - (unit.squadSize - 1) / 2f) * field.Content.Ambush.squadSpacing;
            var position = new Vector3(spot.position[0], spot.position[1], spot.position[2] + offset);
            if (NavMesh.SamplePosition(position, out var hit, 5f, NavMesh.AllAreas)) position = hit.position;

            var body = new GameObject($"{unit.id}_{n}");
            body.transform.position = position;

            var collider = body.AddComponent<CapsuleCollider>();
            collider.height = 1.8f;
            collider.radius = 0.35f;
            collider.center = Vector3.up * 0.9f;

            var agent = body.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.angularSpeed = 480f;
            agent.acceleration = 16f;

            var combatant = body.AddComponent<Combatant>();
            combatant.Init(field, unit, true);
            var weapons = body.AddComponent<WeaponUser>();
            weapons.Init(field, _ => true);
            var member = body.AddComponent<SquadAgent>();
            member.Init(this, field, position, spot.concealment, side);

            var model = await spawner.SpawnAsync(unit, body.transform);
            if (model == null) return;
            combatant.SetAnimator(model);
            weapons.SetAnimator(model);
            member.SetAnimator(model);
        }
    }
}
