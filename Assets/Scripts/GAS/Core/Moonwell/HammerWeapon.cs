namespace RogueLike25D.Moonwell
{
    public sealed class HammerWeapon : WeaponBehavior
    {
        public override bool Heavy => true;
        public override float ConsumeFury(Fighter f)
        {
            float multiplier = .86f + .004f * f.Fury;
            if (!f.Empowered) f.Fury = 0;
            return base.ConsumeFury(f) * multiplier;
        }

        public override void Begin(Fighter f, IWeaponActions actions, float force)
        {
            f.AttackTime = f.ArtTime;
            actions.Signal("quake", f.Pos, default, 126);
            actions.ArtStrike(f, 126, 2.15f * force, WeaponShape.Circle);
        }

        public override void OnArtHit(Fighter f, Enemy e, IWeaponActions actions, bool winding, float damage)
        {
            if (winding) actions.Drain(f, e, 100);
            actions.Push(f, e, (e.Pos - f.Pos).Unit * 102);
        }
    }
}
