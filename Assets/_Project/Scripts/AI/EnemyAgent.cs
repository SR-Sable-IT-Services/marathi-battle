using System.Collections.Generic;
using GanimiKava.Combat;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using GanimiKava.Services;
using UnityEngine;
using UnityEngine.AI;

namespace GanimiKava.AI
{
    /// <summary>Feeds one enemy's senses to its brain and carries out what it decides.</summary>
    public sealed class EnemyAgent : MonoBehaviour
    {
        private EnemyDirector director;
        private Battlefield field;
        private Combatant self;
        private WeaponUser weapons;
        private NavMeshAgent agent;
        private CharacterAnimator animator;
        private Condition condition;
        private IReadOnlyList<Vector3> route;
        private LineRenderer cone;
        private Renderer marker;
        private int waypoint;
        private bool loops;
        private float pause, range, lookTimer, seen;
        private Vec3 seenAt;
        private bool heard;
        private Vector3 heardAt;

        public EnemyBrain Brain { get; private set; }
        public bool Alive => self.Fighter.Alive;
        /// <summary>Part of the level's convoy rather than a reinforcement.</summary>
        internal bool Convoy;
        internal int LootCarried => self.Unit.loot;

        internal void Init(EnemyDirector owner, Battlefield battlefield, Condition levelCondition,
            IReadOnlyList<Vector3> path, bool loop, float side)
        {
            director = owner;
            field = battlefield;
            condition = levelCondition;
            route = path;
            loops = loop;
            self = GetComponent<Combatant>();
            weapons = GetComponent<WeaponUser>();
            agent = GetComponent<NavMeshAgent>();

            var unit = self.Unit;
            var ai = field.Content.Ai;
            var difficulty = field.Difficulty;
            range = DifficultyScaler.VisionRange(unit.perception.visionRange, difficulty, condition);

            var reach = 0f;
            if (weapons.Melee != null) reach = weapons.Melee.range * unit.stats.range * 0.85f;
            if (weapons.Ranged != null) reach = weapons.Ranged.range * unit.stats.range * ai.rangedRangeFraction;

            Brain = new EnemyBrain(ai, field.Content.Behaviors[unit.behaviorId],
                DifficultyScaler.ReactionSeconds(unit.perception.reactionSeconds, difficulty),
                difficulty.alertSpeedMultiplier, reach, side);

            self.Struck = attacker =>
            {
                if (attacker != null) Brain.Alarm(attacker.transform.position.ToVec3());
            };
            field.NoiseMade += Hear;
            BuildIndicators();
        }

        public void SetAnimator(CharacterAnimator driver) => animator = driver;

        private void OnDestroy()
        {
            if (field != null) field.NoiseMade -= Hear;
        }

        private void Hear(Vector3 position, float radius)
        {
            if ((position - transform.position).sqrMagnitude > radius * radius) return;
            heard = true;
            heardAt = position;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            if (!self.Fighter.Alive)
            {
                Fall();
                return;
            }

            var senses = new Senses { Position = transform.position.ToVec3(), Heard = heard, HeardAt = heardAt.ToVec3() };
            heard = false;
            lookTimer -= Time.deltaTime;
            if (lookTimer <= 0f)
            {
                var interval = field.Content.Ai.senseSeconds;
                // The first wait is random so a column does not all look in the same frame.
                lookTimer = lookTimer < -1f ? Random.value * interval : interval;
                var fresh = new Senses();
                Look(ref fresh);
                seen = fresh.Seen;
                seenAt = fresh.SeenAt;
            }
            senses.Seen = seen;
            senses.SeenAt = seenAt;
            SenseFire(ref senses);

            var intent = Brain.Tick(Time.deltaTime, senses);
            if (Brain.TakeCallForHelp()) director.CallForHelp(this);
            if (Brain.State == AlertState.Alarmed) director.RaiseAlarm();

            pause -= Time.deltaTime;
            if (agent.isOnNavMesh) Act(intent);
            animator?.Move(agent.velocity.magnitude / Mathf.Max(0.1f, self.Unit.stats.speed), false);
            ShowState();
        }

        private void Look(ref Senses senses)
        {
            var ai = field.Content.Ai;
            var eye = transform.position + Vector3.up * ai.eyeHeight;
            if (field.InSmoke(transform.position)) return;
            foreach (var other in field.Combatants)
            {
                if (!other.Friendly || !other.Fighter.Alive || field.InSmoke(other.transform.position)) continue;
                var strength = Vision.Strength(eye.ToVec3(), transform.forward.ToVec3(), other.transform.position.ToVec3(),
                    range, self.Unit.perception.visionAngle, other.Concealment, self.Unit.perception.detectsHidden,
                    condition.torchesRevealUnits, ai);
                if (strength <= senses.Seen || Blocked(eye, other.Chest)) continue;
                senses.Seen = strength;
                senses.SeenAt = other.transform.position.ToVec3();
            }
        }

        // Rocks and ridges block sight; other characters do not.
        private static bool Blocked(Vector3 from, Vector3 to) =>
            Physics.Linecast(from, to, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.collider.GetComponentInParent<Combatant>() == null;

        private void SenseFire(ref Senses senses)
        {
            var nearest = float.MaxValue;
            foreach (var fire in field.Fires)
            {
                var distance = (fire - transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                senses.Fire = true;
                senses.FireAt = fire.ToVec3();
            }
        }

        private void Act(Intent intent)
        {
            var ai = field.Content.Ai;
            var speed = self.Unit.stats.speed * condition.moveSpeedMultiplier;
            if (self.Fighter.Stunned)
            {
                agent.isStopped = true;
                return;
            }

            switch (intent.Kind)
            {
                case IntentKind.Patrol:
                    Patrol(speed * ai.patrolSpeedFraction);
                    break;
                case IntentKind.MoveTo:
                    Go(intent.Destination.ToVector3(), Brain.State == AlertState.Alarmed ? speed : speed * ai.searchSpeedFraction);
                    break;
                case IntentKind.Flee:
                    Go(intent.Destination.ToVector3(), speed);
                    break;
                case IntentKind.Watch:
                    agent.isStopped = true;
                    Face(intent.Destination.ToVector3());
                    break;
                case IntentKind.Attack:
                    agent.isStopped = true;
                    Face(intent.Destination.ToVector3());
                    Strike(intent.Destination.ToVector3());
                    break;
            }
        }

        private void Patrol(float speed)
        {
            if (route.Count == 0)
            {
                agent.isStopped = true;
                return;
            }

            var to = route[waypoint] - transform.position;
            to.y = 0f;
            if (to.magnitude <= field.Content.Ai.arriveMetres)
            {
                // The end of the path leads out of the valley.
                if (waypoint == route.Count - 1 && !loops)
                {
                    director.Left(this);
                    return;
                }
                waypoint = (waypoint + 1) % route.Count;
            }
            Go(route[waypoint], speed);
        }

        private void Go(Vector3 destination, float speed)
        {
            agent.isStopped = false;
            agent.speed = speed;
            if ((agent.destination - destination).sqrMagnitude > 1f) agent.SetDestination(destination);
        }

        private void Face(Vector3 point)
        {
            var to = point - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to),
                    agent.angularSpeed * Time.deltaTime);
        }

        private void Strike(Vector3 target)
        {
            if (pause > 0f) return;
            var ai = field.Content.Ai;
            var weapon = weapons.Ranged ?? weapons.Melee;
            if (weapon == null) return;

            if (weapon == weapons.Ranged)
            {
                var from = self.Chest + transform.forward * 0.6f;
                var accuracy = DifficultyScaler.Accuracy(self.Unit.perception.accuracy, field.Difficulty);
                var spread = ai.maxSpreadDegrees * (1f - accuracy);
                var aim = Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0f)
                          * (target + Vector3.up * 1.1f - from);
                if (!weapons.Shoot(from, aim)) return;
            }
            else weapons.Attack(target - transform.position);

            pause = weapon.cooldown + DifficultyScaler.ReactionSeconds(ai.attackPauseSeconds, field.Difficulty);
        }

        private void Fall()
        {
            if (!agent.enabled) return;
            director.Fell(this);
            agent.enabled = false;
            GetComponent<Collider>().enabled = false;
            cone.enabled = false;
            marker.enabled = false;
        }

        // A marker over the head and the edges of the vision cone, so the player can plan around them.
        private void BuildIndicators()
        {
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(transform, false);
            head.transform.localPosition = Vector3.up * 2.6f;
            head.transform.localScale = Vector3.one * 0.25f;
            marker = head.GetComponent<Renderer>();

            var lines = new GameObject("VisionCone");
            lines.transform.SetParent(transform, false);
            cone = lines.AddComponent<LineRenderer>();
            cone.useWorldSpace = false;
            cone.sharedMaterial = marker.sharedMaterial;
            cone.widthMultiplier = 0.06f;

            var half = self.Unit.perception.visionAngle / 2f;
            const int segments = 12;
            cone.positionCount = segments + 3;
            cone.SetPosition(0, Vector3.up * 0.1f);
            for (var i = 0; i <= segments; i++)
            {
                var angle = Mathf.Lerp(-half, half, i / (float)segments);
                cone.SetPosition(i + 1, Quaternion.Euler(0f, angle, 0f) * Vector3.forward * range + Vector3.up * 0.1f);
            }
            cone.SetPosition(segments + 2, Vector3.up * 0.1f);
        }

        private void ShowState()
        {
            var color = Brain.State == AlertState.Alarmed ? Color.red
                : Brain.State == AlertState.Unaware ? Color.white : Color.yellow;
            marker.material.color = color;
            marker.enabled = true;
            cone.enabled = Brain.State != AlertState.Alarmed;
        }
    }
}
