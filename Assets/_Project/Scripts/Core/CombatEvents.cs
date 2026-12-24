namespace GanimiKava.Core
{
    // Published on the EventBus for sound, effects and analytics.
    public readonly struct HitLanded
    {
        public readonly string AttackerUnitId, TargetUnitId;
        public readonly float Damage;

        public HitLanded(string attackerUnitId, string targetUnitId, float damage)
        {
            AttackerUnitId = attackerUnitId;
            TargetUnitId = targetUnitId;
            Damage = damage;
        }
    }

    public readonly struct EnemiesAlarmed { }

    public readonly struct ReinforcementsArrived { }

    public readonly struct UnitFell
    {
        public readonly string UnitId;
        public readonly bool Friendly;

        public UnitFell(string unitId, bool friendly)
        {
            UnitId = unitId;
            Friendly = friendly;
        }
    }
}
