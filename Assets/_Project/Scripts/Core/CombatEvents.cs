namespace GanimiKava.Core
{
    // Published on the EventBus for sound, effects and analytics.
    public readonly struct HitLanded
    {
        public readonly string AttackerUnitId, TargetUnitId;
        public readonly float Damage, X, Y, Z;

        public HitLanded(string attackerUnitId, string targetUnitId, float damage, float x, float y, float z)
        {
            AttackerUnitId = attackerUnitId;
            TargetUnitId = targetUnitId;
            Damage = damage;
            X = x;
            Y = y;
            Z = z;
        }
    }

    public readonly struct Swung
    {
        public readonly float X, Y, Z;
        public Swung(float x, float y, float z) { X = x; Y = y; Z = z; }
    }

    public readonly struct Shot
    {
        public readonly float X, Y, Z;
        public Shot(float x, float y, float z) { X = x; Y = y; Z = z; }
    }

    /// <summary>The moment a trap hits, after its warning.</summary>
    public readonly struct TrapStruck
    {
        public readonly string TrapId;
        public readonly float X, Y, Z;
        public TrapStruck(string trapId, float x, float y, float z) { TrapId = trapId; X = x; Y = y; Z = z; }
    }

    public readonly struct EnemiesAlarmed { }

    public readonly struct AmbushSprung
    {
        public readonly bool Surprise;
        public AmbushSprung(bool surprise) { Surprise = surprise; }
    }

    public readonly struct TrapSprung
    {
        public readonly string TrapId;
        public TrapSprung(string trapId) { TrapId = trapId; }
    }

    public readonly struct ReinforcementsArrived { }

    public readonly struct UnitFell
    {
        public readonly string UnitId;
        public readonly bool Friendly;
        public readonly float X, Y, Z;

        public UnitFell(string unitId, bool friendly, float x, float y, float z)
        {
            UnitId = unitId;
            Friendly = friendly;
            X = x;
            Y = y;
            Z = z;
        }
    }
}
