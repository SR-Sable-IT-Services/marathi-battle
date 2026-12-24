using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    public enum SquadOrder { Hold, Attack, Flank, Retreat }

    public struct SquadSenses
    {
        public Vec3 Position;
        /// <summary>Where this fighter waits in cover.</summary>
        public Vec3 Post;
        public Vec3 Escape;
        public bool HasEnemy;
        public Vec3 Enemy;
    }

    /// <summary>What one squad member does under the current order.</summary>
    public static class SquadBrain
    {
        /// <param name="sprung">Before the ambush everyone lies still.</param>
        /// <param name="ranged">Ranged fighters shoot from where they are while holding.</param>
        /// <param name="side">-1 or 1: which way this squad flanks.</param>
        public static Intent Decide(SquadOrder order, bool sprung, in SquadSenses s, float reach, bool ranged,
            float side, AmbushTuning tuning, float arriveMetres)
        {
            if (order == SquadOrder.Retreat) return Toward(s.Position, s.Escape, arriveMetres);
            if (!sprung) return Toward(s.Position, s.Post, arriveMetres);

            var distance = s.HasEnemy ? Flat(s.Position, s.Enemy) : float.MaxValue;
            if (order == SquadOrder.Hold)
            {
                var limit = ranged ? reach : tuning.squadDefendRadius;
                if (distance <= reach) return At(IntentKind.Attack, s.Enemy);
                return distance <= limit ? At(IntentKind.MoveTo, s.Enemy) : Toward(s.Position, s.Post, arriveMetres);
            }

            if (distance > tuning.squadEngageRadius) return Toward(s.Position, s.Post, arriveMetres);
            if (distance <= reach) return At(IntentKind.Attack, s.Enemy);

            if (order == SquadOrder.Flank && distance > tuning.squadFlankMetres)
            {
                var to = new Vec3(s.Enemy.X - s.Position.X, 0f, s.Enemy.Z - s.Position.Z).Normalized;
                return At(IntentKind.MoveTo, s.Enemy + new Vec3(to.Z, 0f, -to.X) * (tuning.squadFlankMetres * side));
            }
            return At(IntentKind.MoveTo, s.Enemy);
        }

        private static Intent Toward(Vec3 from, Vec3 to, float arriveMetres) =>
            At(Flat(from, to) <= arriveMetres ? IntentKind.Watch : IntentKind.MoveTo, to);

        private static Intent At(IntentKind kind, Vec3 destination) => new Intent { Kind = kind, Destination = destination };

        private static float Flat(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, 0f, a.Z - b.Z).Length;
    }
}
