using System;

namespace GanimiKava.Gameplay
{
    /// <summary>Health, stun and timed buffs of one combatant.</summary>
    public sealed class Fighter
    {
        private float stunLeft, buffLeft, guardLeft;
        private float buff = 1f, guard = 1f;

        public float MaxHealth { get; }
        public float Health { get; private set; }
        public bool Alive => Health > 0f;
        public bool Stunned => stunLeft > 0f;
        public float DamageMultiplier => buffLeft > 0f ? buff : 1f;

        public Fighter(float maxHealth)
        {
            MaxHealth = Health = maxHealth;
        }

        /// <returns>Damage actually taken.</returns>
        public float Hit(float damage, float stunSeconds)
        {
            if (!Alive || damage <= 0f) return 0f;
            var taken = Math.Min(Health, damage * (guardLeft > 0f ? guard : 1f));
            Health -= taken;
            // Guarding also holds the fighter's footing.
            if (guardLeft <= 0f) stunLeft = Math.Max(stunLeft, stunSeconds);
            return taken;
        }

        public void Stun(float seconds) => stunLeft = Math.Max(stunLeft, seconds);

        public void Rally(float damageMultiplier, float seconds)
        {
            buff = damageMultiplier;
            buffLeft = seconds;
        }

        public void Guard(float damageTakenMultiplier, float seconds)
        {
            guard = damageTakenMultiplier;
            guardLeft = seconds;
        }

        public void Revive()
        {
            Health = MaxHealth;
            stunLeft = buffLeft = guardLeft = 0f;
        }

        public void Tick(float deltaTime)
        {
            stunLeft -= deltaTime;
            buffLeft -= deltaTime;
            guardLeft -= deltaTime;
        }
    }
}
