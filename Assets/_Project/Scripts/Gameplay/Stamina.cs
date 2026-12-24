using System;

namespace GanimiKava.Gameplay
{
    public sealed class Stamina
    {
        private readonly float regenPerSecond, regenDelay;
        private float sinceSpent;

        public float Max { get; }
        public float Current { get; private set; }

        public Stamina(float max, float regenPerSecond, float regenDelay)
        {
            Max = Current = max;
            this.regenPerSecond = regenPerSecond;
            this.regenDelay = regenDelay;
            sinceSpent = regenDelay;
        }

        public bool TrySpend(float amount)
        {
            if (amount > Current) return false;
            Drain(amount);
            return true;
        }

        public void Drain(float amount)
        {
            if (amount <= 0f) return;
            Current = Math.Max(0f, Current - amount);
            sinceSpent = 0f;
        }

        public void Tick(float deltaTime)
        {
            sinceSpent += deltaTime;
            if (sinceSpent >= regenDelay) Current = Math.Min(Max, Current + regenPerSecond * deltaTime);
        }
    }
}
