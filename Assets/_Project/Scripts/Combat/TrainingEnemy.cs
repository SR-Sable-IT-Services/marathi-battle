using UnityEngine;

namespace GanimiKava.Combat
{
    /// <summary>Stands still and hits whoever comes close, then gets up again. Real AI arrives in step 6.</summary>
    [RequireComponent(typeof(WeaponUser))]
    public sealed class TrainingEnemy : MonoBehaviour
    {
        private Battlefield field;
        private Combatant self;
        private WeaponUser weapons;
        private float down, wait;

        public void Init(Battlefield battlefield)
        {
            field = battlefield;
            self = GetComponent<Combatant>();
            weapons = GetComponent<WeaponUser>();
        }

        private void Update()
        {
            var body = GetComponent<Collider>();
            body.enabled = self.Fighter.Alive;
            if (!self.Fighter.Alive)
            {
                down += Time.deltaTime;
                if (down >= field.Tuning.respawnSeconds)
                {
                    self.Revive();
                    down = 0f;
                }
                return;
            }

            wait -= Time.deltaTime;
            if (weapons.Melee == null || wait > 0f) return;
            foreach (var other in field.Combatants)
            {
                if (!other.Friendly || !other.Fighter.Alive) continue;
                var to = other.transform.position - transform.position;
                if (to.magnitude > weapons.Melee.range) continue;
                to.y = 0f;
                weapons.Attack(to);
                // A pause between swings, scaled like a reaction, so the player can answer.
                wait = self.Unit.perception.reactionSeconds * field.Difficulty.reactionTimeMultiplier + weapons.Melee.cooldown;
                break;
            }
        }
    }
}
