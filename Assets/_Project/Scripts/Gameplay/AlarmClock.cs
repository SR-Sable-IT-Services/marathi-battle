namespace GanimiKava.Gameplay
{
    /// <summary>The reinforcement countdown. Starts at the first alarm and expires once.</summary>
    public sealed class AlarmClock
    {
        public bool Started { get; private set; }
        public bool Expired => Started && Left <= 0f;
        public float Left { get; private set; }

        public AlarmClock(float seconds) { Left = seconds; }

        public void Start() => Started = true;

        /// <returns>True on the tick it runs out.</returns>
        public bool Tick(float deltaTime)
        {
            if (!Started || Left <= 0f) return false;
            Left -= deltaTime;
            if (Left > 0f) return false;
            Left = 0f;
            return true;
        }
    }
}
