using GanimiKava.Combat;
using GanimiKava.Gameplay;
using GanimiKava.Services;
using UnityEngine;
using UnityEngine.AI;

namespace GanimiKava.AI
{
    /// <summary>One Mavla of a squad: waits in cover, then follows the order given to all.</summary>
    public sealed class SquadAgent : MonoBehaviour
    {
        private SquadCommander commander;
        private Battlefield field;
        private Combatant self;
        private WeaponUser weapons;
        private NavMeshAgent agent;
        private CharacterAnimator animator;
        private Vector3 post;
        private float cover, side, pause;

        internal void Init(SquadCommander owner, Battlefield battlefield, Vector3 waitingPost, float concealment, float flankSide)
        {
            commander = owner;
            field = battlefield;
            post = waitingPost;
            cover = concealment;
            side = flankSide;
            self = GetComponent<Combatant>();
            weapons = GetComponent<WeaponUser>();
            agent = GetComponent<NavMeshAgent>();
            self.Concealment = cover;
            self.Struck = _ => commander.Discovered();
        }

        /// <summary>Index into the commander's orders.</summary>
        public int Squad;

        public void SetAnimator(CharacterAnimator driver) => animator = driver;

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            if (!self.Fighter.Alive)
            {
                if (agent.enabled)
                {
                    agent.enabled = false;
                    GetComponent<Collider>().enabled = false;
                }
                return;
            }

            var sprung = commander.Ambush.Sprung;
            var order = commander.Orders.Of(Squad);
            var holding = order == SquadOrder.Hold;
            self.Concealment = !sprung && holding ? cover : 0f;

            var enemy = Nearest();
            var reach = 0f;
            var ranged = weapons.Ranged != null && weapons.Ammo > 0;
            if (ranged) reach = weapons.Ranged.range * self.Unit.stats.range * field.Content.Ai.rangedRangeFraction;
            else if (weapons.Melee != null) reach = weapons.Melee.range * self.Unit.stats.range * 0.85f;

            var senses = new SquadSenses
            {
                Position = transform.position.ToVec3(),
                Post = post.ToVec3(),
                Escape = commander.EscapeFor(post).ToVec3(),
                // Out of arrows with nothing else to fight with: stay put rather than run at the enemy.
                HasEnemy = enemy != null && reach > 0f,
                Enemy = enemy != null ? enemy.transform.position.ToVec3() : default
            };
            var intent = SquadBrain.Decide(order, sprung, senses, reach, ranged, side, field.Content.Ambush,
                field.Content.Ai.arriveMetres);

            pause -= Time.deltaTime;
            if (agent.isOnNavMesh) Act(intent, enemy);
            animator?.Move(agent.velocity.magnitude / Mathf.Max(0.1f, self.Unit.stats.speed), !sprung);
        }

        private Combatant Nearest()
        {
            Combatant best = null;
            var nearest = float.MaxValue;
            foreach (var other in field.Combatants)
            {
                if (other.Friendly || !other.Fighter.Alive) continue;
                var distance = (other.transform.position - transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                best = other;
            }
            return best;
        }

        private void Act(Intent intent, Combatant enemy)
        {
            if (self.Fighter.Stunned || intent.Kind == IntentKind.Watch)
            {
                agent.isStopped = true;
                return;
            }

            if (intent.Kind == IntentKind.MoveTo)
            {
                agent.isStopped = false;
                agent.speed = self.Unit.stats.speed;
                var destination = intent.Destination.ToVector3();
                if ((agent.destination - destination).sqrMagnitude > 1f) agent.SetDestination(destination);
                return;
            }

            agent.isStopped = true;
            var to = enemy.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(to);
            if (pause > 0f) return;

            var weapon = weapons.Ranged != null && weapons.Ammo > 0 ? weapons.Ranged : weapons.Melee;
            if (weapon == null) return;
            if (weapon == weapons.Ranged)
            {
                var from = self.Chest + transform.forward * 0.6f;
                var spread = field.Content.Ai.maxSpreadDegrees * 0.5f;
                var aim = Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0f)
                          * (enemy.Chest - from);
                if (!weapons.Shoot(from, aim)) return;
            }
            else weapons.Attack(to);
            pause = weapon.cooldown + field.Content.Ai.attackPauseSeconds;
        }
    }
}
