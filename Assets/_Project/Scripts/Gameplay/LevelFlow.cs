using System;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    public enum LevelPhase { Scout, Plan, Stealth, Strike, Withdraw, Result }

    public enum FailReason { None, Spotted, Overrun, Timeout, Abandoned }

    /// <summary>What the flow needs to know about the world, gathered each frame.</summary>
    public struct FlowFacts
    {
        public bool HeroAlive;
        public bool HeroInEscape;
        /// <summary>Every squad fighter still alive has reached an escape zone.</summary>
        public bool SquadsOut;
        public bool ReinforcementsArrived;
        /// <summary>Fraction of the convoy defeated.</summary>
        public float EnemyLosses;
        /// <summary>Nothing of the convoy is left to come, and none of it is still standing in the valley.</summary>
        public bool ConvoyGone;
        /// <summary>Enemies that walked out past the end of their path.</summary>
        public int Leaked;
    }

    /// <summary>Scout, Plan, Stealth, Strike, Withdraw, Result, and how a level is won or lost.</summary>
    public sealed class LevelFlow
    {
        private readonly Level level;
        private readonly AmbushTuning tuning;

        public LevelPhase Phase { get; private set; }
        public bool Won { get; private set; }
        public FailReason Reason { get; private set; }
        /// <summary>HoldPass: seconds the pass has been held since the ambush.</summary>
        public float Held { get; private set; }
        /// <summary>Seconds the hero has waited in an escape zone.</summary>
        public float Waiting { get; private set; }
        /// <summary>Seconds since reinforcements arrived.</summary>
        public float Closing { get; private set; }

        public LevelFlow(Level level, AmbushTuning tuning)
        {
            this.level = level;
            this.tuning = tuning;
        }

        public bool FinishScout() => Move(LevelPhase.Scout, LevelPhase.Plan);

        public bool StartStealth() => Move(LevelPhase.Plan, LevelPhase.Stealth);

        /// <param name="surprise">False when the enemy had already raised the alarm.</param>
        public void Spring(bool surprise)
        {
            if (!Move(LevelPhase.Stealth, LevelPhase.Strike)) return;
            // A night raid depends on getting in unseen.
            if (level.mode == LevelMode.Raid && !surprise) Fail(FailReason.Spotted);
        }

        public bool Withdraw() => level.mode != LevelMode.HoldPass && Move(LevelPhase.Strike, LevelPhase.Withdraw);

        public void Tick(float deltaTime, in FlowFacts facts)
        {
            if (Phase != LevelPhase.Stealth && Phase != LevelPhase.Strike && Phase != LevelPhase.Withdraw) return;

            if (!facts.HeroAlive) { Fail(FailReason.Overrun); return; }

            if (level.mode == LevelMode.HoldPass)
            {
                if (facts.Leaked > 0) { Fail(FailReason.Overrun); return; }
                // Held for long enough, or nobody left to hold it against.
                if (Phase == LevelPhase.Strike && ((Held += deltaTime) >= level.holdSeconds || facts.ConvoyGone)) Win();
                return;
            }

            if (Phase == LevelPhase.Stealth)
            {
                if (facts.ConvoyGone && facts.EnemyLosses < level.winEnemyLosses) Fail(FailReason.Timeout);
                return;
            }

            Waiting = facts.HeroInEscape ? Waiting + deltaTime : 0f;
            if (facts.HeroInEscape && (facts.SquadsOut || Waiting >= tuning.escapeWaitSeconds))
            {
                if (facts.EnemyLosses >= level.winEnemyLosses) Win();
                else Fail(FailReason.Abandoned);
                return;
            }

            if (facts.ReinforcementsArrived && (Closing += deltaTime) >= tuning.escapeGraceSeconds)
                Fail(FailReason.Timeout);
        }

        private bool Move(LevelPhase from, LevelPhase to)
        {
            if (Phase != from) return false;
            Phase = to;
            return true;
        }

        private void Win()
        {
            Won = true;
            Phase = LevelPhase.Result;
        }

        private void Fail(FailReason reason)
        {
            Reason = reason;
            Phase = LevelPhase.Result;
        }
    }
}
