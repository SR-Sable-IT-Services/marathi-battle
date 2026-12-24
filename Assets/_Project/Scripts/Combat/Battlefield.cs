using System.Collections.Generic;
using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Gameplay;
using UnityEngine;

namespace GanimiKava.Combat
{
    /// <summary>What combatants share: rules, difficulty, who is fighting, and the arrows in flight.</summary>
    public sealed class Battlefield : MonoBehaviour
    {
        public ContentRegistry Content { get; private set; }
        public DifficultyProfile Difficulty { get; private set; }
        public EventBus Events { get; private set; }
        public CombatTuning Tuning => Content.Combat;
        public readonly List<Combatant> Combatants = new List<Combatant>();

        /// <summary>Burning spots that frighten some enemies. Traps add to this.</summary>
        public readonly List<Vector3> Fires = new List<Vector3>();
        /// <summary>Active smoke traps. Nothing sees into or out of them.</summary>
        public readonly List<TrapDevice> Smokes = new List<TrapDevice>();

        public bool InSmoke(Vector3 position)
        {
            foreach (var smoke in Smokes)
                if ((smoke.transform.position - position).sqrMagnitude <= smoke.Trap.radius * smoke.Trap.radius)
                    return true;
            return false;
        }

        /// <summary>A sound at a position, heard out to a radius.</summary>
        public event System.Action<Vector3, float> NoiseMade;

        private Pool<Projectile> projectiles;

        public void MakeNoise(Vector3 position, float radius) => NoiseMade?.Invoke(position, radius);

        public void Init(ContentRegistry content, DifficultyProfile difficulty, EventBus events)
        {
            Content = content;
            Difficulty = difficulty;
            Events = events;
            projectiles = new Pool<Projectile>(() => Projectile.Create(this));
        }

        public void Fire(Combatant shooter, Weapon weapon, Vector3 from, Vector3 direction) =>
            projectiles.Get().Launch(shooter, weapon, from, direction);

        internal void Recycle(Projectile projectile) => projectiles.Return(projectile);

        /// <summary>Living opponents of one side, with the chest positions used for aiming.</summary>
        public void Opponents(bool friendly, List<Combatant> found, List<Vec3> positions)
        {
            found.Clear();
            positions.Clear();
            foreach (var other in Combatants)
            {
                if (other.Friendly == friendly || !other.Fighter.Alive) continue;
                found.Add(other);
                positions.Add(other.Chest.ToVec3());
            }
        }
    }

    public static class VectorExtensions
    {
        public static Vec3 ToVec3(this Vector3 v) => new Vec3(v.x, v.y, v.z);
        public static Vector3 ToVector3(this Vec3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
