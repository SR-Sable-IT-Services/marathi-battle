using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Gameplay;
using UnityEngine;

namespace GanimiKava.Combat
{
    /// <summary>A placed trap. Hurts enemies only. Grass fire frightens beasts; smoke blinds.</summary>
    public sealed class TrapDevice : MonoBehaviour
    {
        private Battlefield field;
        private TrapTimer timer;
        private GameObject effect;

        public Trap Trap { get; private set; }
        public bool Ready => timer.Phase == TrapPhase.Ready;

        public void Init(Battlefield battlefield, Trap trap)
        {
            field = battlefield;
            Trap = trap;
            timer = new TrapTimer(trap);
        }

        public bool Pull()
        {
            if (!timer.Pull()) return false;
            // A ring on the ground warns where it will strike.
            effect = Disc(Trap.radius, 0.03f, new Color(0.9f, 0.3f, 0.1f));
            field.Events.Publish(new TrapSprung(Trap.id));
            return true;
        }

        private void Update()
        {
            var tick = timer.Tick(Time.deltaTime);
            if (tick.Struck) Strike();
            if (tick.Burn > 0f) Hurt(tick.Burn, 0f);
            if (!tick.Ended) return;

            if (Trap.type == TrapType.GrassFire) field.Fires.Remove(transform.position);
            if (Trap.type == TrapType.Smoke) field.Smokes.Remove(this);
            if (effect != null) Destroy(effect, 0.4f);
        }

        private void Strike()
        {
            field.MakeNoise(transform.position, field.Content.Ai.noiseAttack * 2f);
            var at = transform.position;
            field.Events.Publish(new TrapStruck(Trap.id, at.x, at.y, at.z));
            switch (Trap.type)
            {
                case TrapType.GrassFire:
                    field.Fires.Add(transform.position);
                    Replace(Disc(Trap.radius, 0.6f, new Color(1f, 0.45f, 0.05f)));
                    break;
                case TrapType.Smoke:
                    field.Smokes.Add(this);
                    Replace(Disc(Trap.radius, 0.8f, new Color(0.6f, 0.6f, 0.6f)));
                    break;
                default:
                    Hurt(Trap.damage, Trap.knockbackMetres);
                    Replace(Disc(Trap.radius, 1f, new Color(0.4f, 0.3f, 0.2f)));
                    break;
            }
        }

        private void Hurt(float damage, float knockback)
        {
            // Copied, because a fallen unit must not disturb the loop.
            foreach (var target in field.Combatants.ToArray())
            {
                if (target.Friendly || !target.Fighter.Alive) continue;
                if (Vector3.Distance(target.transform.position, transform.position) <= Trap.radius)
                    target.TakeHit(null, damage, transform.position, knockback);
            }
        }

        private void Replace(GameObject next)
        {
            if (effect != null) Destroy(effect);
            effect = next;
        }

        private GameObject Disc(float radius, float height, Color color)
        {
            var shape = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(shape.GetComponent<Collider>());
            shape.transform.SetParent(transform, false);
            shape.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
            shape.transform.localPosition = Vector3.up * (height / 2f);
            shape.GetComponent<Renderer>().material.color = color;
            return shape;
        }
    }
}
