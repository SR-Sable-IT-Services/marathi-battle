using System;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    public enum AlertState { Unaware, Suspicious, Alarmed, Searching }

    public enum IntentKind { Patrol, Watch, MoveTo, Attack, Flee }

    public struct Senses
    {
        public Vec3 Position;
        /// <summary>Strength from <see cref="Vision.Strength"/> for the clearest target; 0 when none.</summary>
        public float Seen;
        public Vec3 SeenAt;
        public bool Heard;
        public Vec3 HeardAt;
        public bool Fire;
        public Vec3 FireAt;
    }

    public struct Intent
    {
        public IntentKind Kind;
        public Vec3 Destination;
    }

    /// <summary>Alert states and decisions of one enemy, without any engine types.</summary>
    public sealed class EnemyBrain
    {
        private readonly AiTuning tuning;
        private readonly Behavior behavior;
        private readonly float noticeSeconds, alertSpeed, attackRange, side;
        private float unseen, searching, alarmedFor;
        private bool called;
        private int searchPoint;

        public AlertState State { get; private set; }
        public float Awareness { get; private set; }
        public Vec3 LastKnown { get; private set; }

        /// <param name="noticeSeconds">Time to notice a target in plain view, already scaled by difficulty.</param>
        /// <param name="side">-1 or 1: which way this one flanks.</param>
        public EnemyBrain(AiTuning tuning, Behavior behavior, float noticeSeconds, float alertSpeed, float attackRange,
            float side)
        {
            this.tuning = tuning;
            this.behavior = behavior;
            this.noticeSeconds = noticeSeconds;
            this.alertSpeed = alertSpeed;
            this.attackRange = attackRange;
            this.side = side;
        }

        /// <summary>A shout from an ally, or being hit.</summary>
        public void Alarm(Vec3 threat)
        {
            LastKnown = threat;
            Awareness = 1f;
            unseen = 0f;
            State = AlertState.Alarmed;
        }

        /// <summary>True once, when this enemy gets round to shouting for help.</summary>
        public bool TakeCallForHelp()
        {
            if (called || !behavior.callsForHelp || State != AlertState.Alarmed || alarmedFor < tuning.callDelaySeconds)
                return false;
            called = true;
            return true;
        }

        public Intent Tick(float deltaTime, in Senses senses)
        {
            Notice(deltaTime, senses);
            alarmedFor = State == AlertState.Alarmed ? alarmedFor + deltaTime : 0f;

            if (behavior.fearsFire && senses.Fire && Flat(senses.Position, senses.FireAt) <= tuning.fireFearRadius)
                return Away(senses.Position, senses.FireAt);

            switch (State)
            {
                case AlertState.Suspicious:
                    // Stop and look while unsure; walk over once the sign is gone.
                    return senses.Seen > 0f
                        ? new Intent { Kind = IntentKind.Watch, Destination = LastKnown }
                        : Move(LastKnown);

                case AlertState.Alarmed:
                    return Fight(senses);

                case AlertState.Searching:
                    if (Flat(senses.Position, LastSearchSpot()) <= tuning.arriveMetres) searchPoint++;
                    return Move(LastSearchSpot());

                default:
                    return new Intent { Kind = IntentKind.Patrol };
            }
        }

        private void Notice(float deltaTime, in Senses senses)
        {
            if (senses.Seen > 0f)
            {
                LastKnown = senses.SeenAt;
                unseen = 0f;
                Awareness = Math.Min(1f, Awareness + senses.Seen * alertSpeed * deltaTime / noticeSeconds);
                if (Awareness >= 1f || State == AlertState.Searching) Alarm(senses.SeenAt);
                else if (Awareness >= tuning.suspiciousAt && State == AlertState.Unaware) State = AlertState.Suspicious;
                return;
            }

            if (senses.Heard && State != AlertState.Alarmed)
            {
                LastKnown = senses.HeardAt;
                Awareness = Math.Max(Awareness, tuning.suspiciousAt);
                if (State == AlertState.Unaware) State = AlertState.Suspicious;
                return;
            }

            unseen += deltaTime;
            if (State == AlertState.Alarmed)
            {
                if (unseen < tuning.loseSightSeconds) return;
                State = AlertState.Searching;
                searching = 0f;
                searchPoint = 0;
            }
            else if (State == AlertState.Searching)
            {
                searching += deltaTime;
                if (searching < tuning.searchSeconds) return;
                State = AlertState.Unaware;
                Awareness = 0f;
                called = false;
            }
            else
            {
                // Keep wondering until the spot has been checked, or for too long to reach it.
                if (State == AlertState.Suspicious && unseen < tuning.searchSeconds
                    && Flat(senses.Position, LastKnown) > tuning.arriveMetres) return;
                Awareness = Math.Max(0f, Awareness - tuning.awarenessDecayPerSecond * deltaTime);
                if (Awareness <= 0f) State = AlertState.Unaware;
            }
        }

        private Intent Fight(in Senses senses)
        {
            if (behavior.flees) return Away(senses.Position, LastKnown);
            if (!behavior.fights) return new Intent { Kind = IntentKind.Watch, Destination = LastKnown };

            var distance = Flat(senses.Position, LastKnown);
            if (distance <= attackRange && senses.Seen > 0f)
                return new Intent { Kind = IntentKind.Attack, Destination = LastKnown };

            // Flankers swing wide until they are fairly close.
            if (behavior.flanks && distance > tuning.flankMetres)
            {
                var to = new Vec3(LastKnown.X - senses.Position.X, 0f, LastKnown.Z - senses.Position.Z).Normalized;
                var across = new Vec3(to.Z, 0f, -to.X) * (tuning.flankMetres * side);
                return Move(LastKnown + across);
            }
            return Move(LastKnown);
        }

        // The last known spot first, then points around it.
        private Vec3 LastSearchSpot()
        {
            if (searchPoint == 0) return LastKnown;
            var angle = searchPoint * 2.4 * side;
            return LastKnown + new Vec3((float)Math.Cos(angle), 0f, (float)Math.Sin(angle)) * tuning.searchRadius;
        }

        private Intent Away(Vec3 from, Vec3 threat)
        {
            var away = new Vec3(from.X - threat.X, 0f, from.Z - threat.Z).Normalized;
            if (away.Length < 0.5f) away = new Vec3(side, 0f, 0f);
            return new Intent { Kind = IntentKind.Flee, Destination = from + away * tuning.fleeMetres };
        }

        private static Intent Move(Vec3 destination) => new Intent { Kind = IntentKind.MoveTo, Destination = destination };

        private static float Flat(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, 0f, a.Z - b.Z).Length;
    }
}
