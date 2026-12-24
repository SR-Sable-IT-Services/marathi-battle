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
        private readonly List<Combatant> members = new List<Combatant>();

        /// <summary>Squad fighters placed in the plan.</summary>
        public int Started { get; private set; }

        public Ambush Ambush { get; private set; }
        public SquadOrders Orders { get; } = new SquadOrders();
        private readonly List<string> names = new List<string>();

        /// <summary>Name key of the chosen squad with its number, or null for all.</summary>
        public string SelectedName => Orders.Selected < 0 ? null : names[Orders.Selected];
        /// <summary>A hidden fighter was hit before the horn.</summary>
        public System.Action Discovered;

        /// <param name="choices">Cover spot id to the squad waiting there.</param>
        public async System.Threading.Tasks.Task Init(Battlefield battlefield, CharacterSpawner spawner, Level currentLevel,
            Ambush ambush, IReadOnlyDictionary<string, string> choices, System.Func<string, Unit> unitFor)
        {
            field = battlefield;
            level = currentLevel;
            Ambush = ambush;

            var placed = new List<(Unit unit, CoverSpot spot, float side)>();
            foreach (var spot in level.coverSpots)
            {
                if (!choices.TryGetValue(spot.id, out var id)) continue;
                var unit = unitFor(id);
                placed.Add((unit, spot, placed.Count % 2 == 0 ? 1f : -1f));
                Started += unit.squadSize;
                Orders.Add();
                names.Add(unit.nameKey);
            }

            for (var group = 0; group < placed.Count; group++)
            {
                var (unit, spot, side) = placed[group];
                for (var n = 0; n < unit.squadSize; n++)
                {
                    if (this == null) return;
                    await Spawn(spawner, unit, spot, n, side, group);
                }
            }
        }

        /// <summary>True when no living fighter is still outside an escape zone.</summary>
        public bool AllOut(System.Predicate<Vector3> inZone)
        {
            foreach (var member in members)
                if (member != null && member.Fighter.Alive && !inZone(member.transform.position))
                    return false;
            return true;
        }

        /// <param name="inZone">Null counts everyone still standing.</param>
        public int Survivors(System.Predicate<Vector3> inZone)
        {
            var count = 0;
            foreach (var member in members)
                if (member != null && member.Fighter.Alive && (inZone == null || inZone(member.transform.position)))
                    count++;
            return count;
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

        private async System.Threading.Tasks.Task Spawn(CharacterSpawner spawner, Unit unit, CoverSpot spot, int n, float side, int group)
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
            members.Add(combatant);
            var weapons = body.AddComponent<WeaponUser>();
            weapons.Init(field, _ => true);
            var member = body.AddComponent<SquadAgent>();
            member.Init(this, field, position, spot.concealment, side);
            member.Squad = group;

            var model = await spawner.SpawnAsync(unit, body.transform);
            if (model == null) return;
            combatant.SetAnimator(model);
            weapons.SetAnimator(model);
            member.SetAnimator(model);
        }
    }
}
