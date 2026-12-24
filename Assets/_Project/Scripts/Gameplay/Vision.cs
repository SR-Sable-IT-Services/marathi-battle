using System;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    public static class Vision
    {
        /// <summary>How clearly a target is seen: 0 = not at all, 1 = plain view at point blank.</summary>
        /// <param name="range">Already scaled by difficulty and weather.</param>
        /// <param name="concealment">The target's cover, 0..1.</param>
        public static float Strength(Vec3 eye, Vec3 forward, Vec3 target, float range, float angle, float concealment,
            bool detectsHidden, bool torches, AiTuning tuning)
        {
            var to = new Vec3(target.X - eye.X, 0f, target.Z - eye.Z);
            var distance = to.Length;
            if (distance > range) return 0f;

            // Very close things are noticed even from behind.
            var close = distance <= tuning.closeSenseRadius;
            if (!close && Vec3.Angle(new Vec3(forward.X, 0f, forward.Z), to) > angle / 2f) return 0f;

            var cover = concealment;
            if (detectsHidden) cover *= tuning.hiddenSightMultiplier;
            if (torches && distance <= tuning.torchRadius) cover *= distance / tuning.torchRadius;

            return (1f - tuning.distanceFalloff * (distance / range)) * (1f - Math.Max(0f, Math.Min(1f, cover)));
        }
    }
}
