using System.Collections.Generic;

namespace GanimiKava.Gameplay
{
    public static class Aim
    {
        /// <summary>A blow lands if the target is within reach and inside the arc in front (flat ground distance).</summary>
        public static bool InArc(Vec3 from, Vec3 forward, Vec3 target, float range, float arcDegrees)
        {
            var to = new Vec3(target.X - from.X, 0f, target.Z - from.Z);
            var length = to.Length;
            if (length > range) return false;
            return length < 0.01f || Vec3.Angle(new Vec3(forward.X, 0f, forward.Z), to) <= arcDegrees / 2f;
        }

        /// <summary>Index of the target closest to the aim line within the cone and range, or -1.</summary>
        public static int BestTarget(Vec3 origin, Vec3 direction, IReadOnlyList<Vec3> targets, float maxDegrees, float range)
        {
            var best = -1;
            var bestAngle = maxDegrees;
            for (var i = 0; i < targets.Count; i++)
            {
                var to = targets[i] - origin;
                if (to.Length > range) continue;
                var angle = Vec3.Angle(direction, to);
                if (angle > bestAngle) continue;
                best = i;
                bestAngle = angle;
            }
            return best;
        }

        /// <summary>Bends the aim toward the best target. Strength 0 leaves it alone, 1 points straight at the target.</summary>
        public static Vec3 Assist(Vec3 origin, Vec3 direction, IReadOnlyList<Vec3> targets, float strength,
            float maxDegrees, float range)
        {
            var aim = direction.Normalized;
            if (strength <= 0f) return aim;
            var index = BestTarget(origin, aim, targets, maxDegrees * strength, range);
            if (index < 0) return aim;
            var wanted = (targets[index] - origin).Normalized;
            return (aim * (1f - strength) + wanted * strength).Normalized;
        }
    }
}
