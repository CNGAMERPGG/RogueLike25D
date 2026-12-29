namespace RogueLike25D.Moonwell
{
    // Shared by the simulation and telegraphs. A preview needs only the archetype and pattern.
    public readonly struct EnemyProfile
    {
        public const float GuardRadius = 15, BossRadius = 37;
        public const float ProjectileSpeed = 285;
        readonly bool Boss, Ranged;
        readonly Pattern Attack;

        public EnemyProfile(bool boss, bool ranged, Pattern attack)
        {
            Boss = boss;
            Ranged = ranged;
            Attack = attack;
        }

        public float ImpactRadius => Boss ? 62 : 44;
        public float HalfAngle => Boss ? 1.85f : 1.27f;
        public float SweepRadius => Boss ? 202 : Attack == Pattern.Heavy ? 134 : 108;
        public float Width => Boss ? 54 : 25;
        public float Radius => Boss ? BossRadius : GuardRadius;
        public float Range => Boss ? 295 : Ranged ? 310 : 127;
        public float Tell => Attack == Pattern.Rain ? (Boss ? .87f : 1.03f) :
            Boss ? (Attack == Pattern.Barrage ? .42f : Attack == Pattern.Nova ? .78f : .55f) : Ranged ? .23f :
            Attack == Pattern.Heavy ? .85f : Attack == Pattern.Sweep ? .45f : .55f;
    }
}
