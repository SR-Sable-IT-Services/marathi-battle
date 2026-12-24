using GanimiKava.Content;
using UnityEngine;

namespace GanimiKava.Combat
{
    /// <summary>A pooled arrow or stone. Swept each frame so it cannot skip through a target.</summary>
    public sealed class Projectile : MonoBehaviour
    {
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private Battlefield field;
        private Combatant shooter;
        private Vector3 velocity;
        private float damage, life;

        internal static Projectile Create(Battlefield field)
        {
            var shape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(shape.GetComponent<Collider>());
            shape.name = "Projectile";
            shape.transform.SetParent(field.transform, false);
            shape.transform.localScale = new Vector3(0.06f, 0.06f, 0.8f);
            shape.GetComponent<Renderer>().material.color = new Color(0.9f, 0.85f, 0.6f);
            var projectile = shape.AddComponent<Projectile>();
            projectile.field = field;
            return projectile;
        }

        internal void Launch(Combatant from, Weapon weapon, Vector3 position, Vector3 direction)
        {
            shooter = from;
            damage = weapon.damage * from.Unit.stats.damage * from.Fighter.DamageMultiplier;
            velocity = direction.normalized * weapon.projectileSpeed;
            life = field.Tuning.projectileLifetimeSeconds;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(velocity));
            gameObject.SetActive(true);
        }

        private void Update()
        {
            life -= Time.deltaTime;
            velocity += Vector3.down * (field.Tuning.projectileGravity * Time.deltaTime);
            var step = velocity * Time.deltaTime;

            var count = Physics.SphereCastNonAlloc(transform.position, field.Tuning.projectileRadius, step.normalized,
                hits, step.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            // Nearest thing that is not the shooter or one of their own side.
            var nearest = float.MaxValue;
            Combatant struck = null;
            for (var i = 0; i < count; i++)
            {
                var other = hits[i].collider.GetComponentInParent<Combatant>();
                if (other != null && (shooter == null || other.Friendly == shooter.Friendly || !other.Fighter.Alive)) continue;
                if (hits[i].distance >= nearest) continue;
                nearest = hits[i].distance;
                struck = other;
            }

            if (nearest < float.MaxValue || life <= 0f)
            {
                if (shooter != null && shooter.Friendly) field.MakeNoise(transform.position, field.Tuning.projectileRadius + field.Content.Ai.noiseImpact);
                if (struck != null) struck.TakeHit(shooter, damage, transform.position - step, field.Tuning.knockbackMetres);
                gameObject.SetActive(false);
                field.Recycle(this);
                return;
            }

            transform.SetPositionAndRotation(transform.position + step, Quaternion.LookRotation(velocity));
        }
    }
}
