namespace RogueLike25D.Moonwell
{
    public sealed class MagicSword : WeaponBehavior
    {
        public override bool Lightning => true;
        public override float FuryGain => 13;

        public override void Begin(Fighter f, IWeaponActions actions, float force)
        {
            f.AttackTime = f.ArtTime;
            actions.Dash(f, f.Aim * 68);
            actions.Signal("bolt", f.Pos, f.Pos + f.Aim * 172);
            actions.ArtStrike(f, f.Empowered ? 245 : 152, (1.85f + f.StatValue(Stat.Power) / 55) * force, WeaponShape.Cone);
        }

        public override void OnArtHit(Fighter f, Enemy e, IWeaponActions actions, bool winding, float damage) =>
            actions.Drain(f, e, System.Math.Min(100, damage * 1.3f));
    }
}
