using System;
using System.Collections.Generic;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    public enum TrapPhase { Ready, Warning, Active, Spent }

    public struct TrapTick
    {
        /// <summary>The trap strikes this frame.</summary>
        public bool Struck;
        /// <summary>Burn damage due this frame.</summary>
        public float Burn;
        public bool Ended;
    }

    /// <summary>One-use trap timing. Fire burns over time; smoke only lingers; the rest hit once.</summary>
    public sealed class TrapTimer
    {
        private readonly Trap trap;
        private float left, sinceBurn;

        public TrapPhase Phase { get; private set; }

        public TrapTimer(Trap trap) { this.trap = trap; }

        public bool Pull()
        {
            if (Phase != TrapPhase.Ready) return false;
            Phase = TrapPhase.Warning;
            left = trap.delaySeconds;
            return true;
        }

        public TrapTick Tick(float deltaTime)
        {
            var result = new TrapTick();
            if (Phase == TrapPhase.Warning)
            {
                left -= deltaTime;
                if (left > 0f) return result;
                Phase = TrapPhase.Active;
                left = Lingers ? trap.durationSeconds : 0f;
                result.Struck = true;
            }

            if (Phase != TrapPhase.Active) return result;

            if (trap.type == TrapType.GrassFire)
            {
                // In whole seconds, so damage does not depend on the frame rate.
                sinceBurn += Math.Min(deltaTime, Math.Max(0f, left));
                while (sinceBurn >= 1f)
                {
                    sinceBurn -= 1f;
                    result.Burn += trap.damage;
                }
            }

            left -= deltaTime;
            if (left <= 0f)
            {
                Phase = TrapPhase.Spent;
                result.Ended = true;
            }
            return result;
        }

        private bool Lingers => trap.type == TrapType.GrassFire || trap.type == TrapType.Smoke;

        /// <summary>The trap that would catch the most enemies; with none in reach, the one nearest the hero. -1 if none ready.</summary>
        public static int Choose(IReadOnlyList<Vec3> traps, IReadOnlyList<float> radii, IReadOnlyList<bool> ready,
            IReadOnlyList<Vec3> enemies, Vec3 hero)
        {
            var best = -1;
            var bestCount = -1;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < traps.Count; i++)
            {
                if (!ready[i]) continue;
                var count = 0;
                foreach (var enemy in enemies)
                    if ((enemy - traps[i]).Length <= radii[i]) count++;

                var distance = (traps[i] - hero).Length;
                if (count < bestCount || count == bestCount && distance >= bestDistance) continue;
                best = i;
                bestCount = count;
                bestDistance = distance;
            }
            return best;
        }
    }
}
