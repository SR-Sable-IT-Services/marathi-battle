using System;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    public struct SwingTick
    {
        /// <summary>A new swing began this frame; Step says which one.</summary>
        public bool Started;
        /// <summary>The blow lands this frame.</summary>
        public bool Hit;
        public int Step;
    }

    /// <summary>Chains swings: press during a swing or shortly after it to continue the combo.</summary>
    public sealed class MeleeCombo
    {
        private readonly Weapon weapon;
        private readonly CombatTuning tuning;
        private readonly Func<float, bool> spendStamina;
        private float time, window, recovery;
        private bool queued, landed, announced;
        private int step = -1;

        public bool Swinging { get; private set; }
        public bool IsFinisher => step == weapon.comboHits - 1;
        public float DamageScale => 1f + tuning.comboDamageStep * Math.Max(0, step);

        public MeleeCombo(Weapon weapon, CombatTuning tuning, Func<float, bool> spendStamina)
        {
            this.weapon = weapon;
            this.tuning = tuning;
            this.spendStamina = spendStamina;
        }

        public void Press()
        {
            if (Swinging) queued = true;
            else if (recovery <= 0f) Begin(window > 0f && step + 1 < weapon.comboHits ? step + 1 : 0);
        }

        public void Cancel()
        {
            Swinging = queued = announced = false;
            window = 0f;
            step = -1;
        }

        public SwingTick Tick(float deltaTime)
        {
            var result = new SwingTick { Step = step };
            recovery -= deltaTime;

            if (!Swinging)
            {
                window -= deltaTime;
                return result;
            }

            result.Started = announced;
            announced = false;
            time += deltaTime;

            if (!landed && time >= weapon.cooldown * tuning.hitAtFraction) result.Hit = landed = true;

            if (time >= weapon.cooldown)
            {
                Swinging = false;
                if (IsFinisher) recovery = tuning.finisherRecoverySeconds;
                else
                {
                    window = tuning.comboWindowSeconds;
                    if (queued) Begin(step + 1);
                }
                queued = false;
            }
            return result;
        }

        private void Begin(int next)
        {
            if (!spendStamina(weapon.staminaCost)) return;
            step = next;
            time = window = 0f;
            Swinging = announced = true;
            landed = false;
        }
    }
}
