namespace RogueLike25D.Moonwell
{
    public sealed class SpearWeapon : WeaponBehavior
    {
        public override float ArtDuration => .35f;
        public override float SweepStun => .24f;

        public override void Begin(Fighter f, IWeaponActions actions, float force)
        {
            float reach = f.Empowered ? 216 : 165;
            f.AttackTime = f.ArtTime;
            actions.Signal("pierce", f.Pos, f.Pos + f.Aim * reach, reach, f.Id);
            actions.ArtStrike(f, reach, 1.95f * force, WeaponShape.Pierce);
        }

        public override void OnArtHit(Fighter f, Enemy e, IWeaponActions actions, bool winding, float damage)
        {
            if (e.Hp <= 0) return;
            actions.Shred(e, 3, .25f);
            actions.Push(f, e, f.Aim * 82);
        }
    }
}
