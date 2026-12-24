using System;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    /// <summary>Whether the ambush has begun, and whether it caught the enemy unaware.</summary>
    public sealed class Ambush
    {
        public bool Sprung { get; private set; }
        public bool Surprise { get; private set; }

        /// <returns>True the first time only.</returns>
        public bool Spring(bool enemyAlreadyAlarmed)
        {
            if (Sprung) return false;
            Sprung = true;
            Surprise = !enemyAlreadyAlarmed;
            return true;
        }
    }

    /// <summary>Game speed after the horn: slow, then easing back. Fed with real time.</summary>
    public sealed class SlowMotion
    {
        private readonly AmbushTuning tuning;
        private float elapsed = float.MaxValue;

        public SlowMotion(AmbushTuning tuning) { this.tuning = tuning; }

        public void Start() => elapsed = 0f;

        public float Tick(float realDeltaTime)
        {
            if (elapsed == float.MaxValue) return 1f;
            elapsed += realDeltaTime;
            if (elapsed < tuning.slowSeconds) return tuning.slowScale;

            var back = tuning.slowEaseSeconds <= 0f ? 1f : (elapsed - tuning.slowSeconds) / tuning.slowEaseSeconds;
            if (back < 1f) return tuning.slowScale + (1f - tuning.slowScale) * back;
            elapsed = float.MaxValue;
            return 1f;
        }
    }

    /// <summary>A camera kick that fades out: 1 at the start, 0 when over.</summary>
    public sealed class Punch
    {
        private readonly float seconds;
        private float left;

        public Punch(float seconds) { this.seconds = seconds; }

        public void Start() => left = seconds;

        public float Tick(float realDeltaTime)
        {
            left = Math.Max(0f, left - realDeltaTime);
            var t = seconds > 0f ? left / seconds : 0f;
            return t * t;
        }
    }
}
