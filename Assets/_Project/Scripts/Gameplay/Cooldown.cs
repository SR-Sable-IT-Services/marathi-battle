using System;

namespace GanimiKava.Gameplay
{
    public sealed class Cooldown
    {
        private readonly float seconds;

        public float Left { get; private set; }
        public bool Ready => Left <= 0f;

        public Cooldown(float seconds) { this.seconds = seconds; }

        public bool TryUse()
        {
            if (!Ready) return false;
            Left = seconds;
            return true;
        }

        public void Tick(float deltaTime) => Left = Math.Max(0f, Left - deltaTime);
    }
}
