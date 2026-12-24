using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Gameplay;
using GanimiKava.Services;
using UnityEngine;

namespace GanimiKava.Combat
{
    /// <summary>Anything that can be hit: health, hit reaction, knockback, falling and the health bar.</summary>
    public sealed class Combatant : MonoBehaviour
    {
        private Battlefield field;
        private CharacterAnimator animator;
        private Transform bar;
        private Vector3 push;
        private float pushLeft;

        public Unit Unit { get; private set; }
        public Fighter Fighter { get; private set; }
        public bool Friendly { get; private set; }
        /// <summary>Set while dodging.</summary>
        public bool Untouchable;
        /// <summary>How well cover hides this one from enemies, 0..1.</summary>
        public float Concealment;
        /// <summary>Raised when damage is taken, with the attacker if known.</summary>
        public System.Action<Combatant> Struck;
        public Vector3 Chest => transform.position + Vector3.up * 1.1f;
        /// <summary>Extra knockback movement this frame, for owners that move through a CharacterController.</summary>
        public Vector3 Knockback { get; private set; }

        public void Init(Battlefield battlefield, Unit unit, bool showBar)
        {
            field = battlefield;
            Unit = unit;
            Friendly = unit.role != UnitRole.Enemy;
            Fighter = new Fighter(unit.stats.health);
            field.Combatants.Add(this);
            if (showBar) bar = CreateBar();
        }

        private void OnDestroy()
        {
            if (field != null) field.Combatants.Remove(this);
        }

        public void SetAnimator(CharacterAnimator driver) => animator = driver;

        public void TakeHit(Combatant attacker, float damage, Vector3 from, float knockbackMetres)
        {
            if (Untouchable || !Fighter.Alive) return;
            if (Friendly) damage = DifficultyScaler.DamageTaken(damage, field.Difficulty);
            var taken = Fighter.Hit(damage, field.Tuning.hitStunSeconds);
            if (taken <= 0f) return;

            var away = transform.position - from;
            away.y = 0f;
            pushLeft = field.Tuning.knockbackSeconds;
            push = away.normalized * (knockbackMetres / pushLeft);

            Struck?.Invoke(attacker);
            field.Events.Publish(new HitLanded(attacker != null ? attacker.Unit.id : null, Unit.id, taken,
                transform.position.x, transform.position.y, transform.position.z));
            if (Fighter.Alive) animator?.PlayHit();
            else
            {
                animator?.SetFallen(true);
                field.Events.Publish(new UnitFell(Unit.id, Friendly,
                    transform.position.x, transform.position.y, transform.position.z));
            }
        }

        public void Revive()
        {
            Fighter.Revive();
            pushLeft = 0f;
            animator?.SetFallen(false);
        }

        private void Update()
        {
            Fighter.Tick(Time.deltaTime);

            Knockback = pushLeft > 0f ? push * Mathf.Min(Time.deltaTime, pushLeft) : Vector3.zero;
            pushLeft -= Time.deltaTime;
            if (Knockback != Vector3.zero && GetComponent<CharacterController>() == null)
            {
                var agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null && agent.isOnNavMesh) agent.Move(Knockback);
                else transform.position += Knockback;
            }

            if (bar == null) return;
            bar.gameObject.SetActive(Fighter.Alive && Fighter.Health < Fighter.MaxHealth);
            bar.localScale = new Vector3(Fighter.Health / Fighter.MaxHealth, 0.08f, 0.08f);
        }

        private Transform CreateBar()
        {
            var shape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(shape.GetComponent<Collider>());
            shape.GetComponent<Renderer>().material.color = Friendly ? Color.green : Color.red;
            shape.transform.SetParent(transform, false);
            shape.transform.localPosition = Vector3.up * 2.3f;
            return shape.transform;
        }
    }
}
