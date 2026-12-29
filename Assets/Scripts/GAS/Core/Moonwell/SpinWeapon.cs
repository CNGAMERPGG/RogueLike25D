namespace RogueLike25D.Moonwell
{
    // Greatsword and twins share one repeated attack, with different timing and movement.
    public sealed class SpinWeapon : WeaponBehavior
    {
        readonly int count;
        readonly float interval, reach, multiplier, cosine;
        public override bool Heavy { get; }
        public override float ConeCosine => cosine;

        public SpinWeapon(int count, float interval, float reach, float multiplier, bool heavy, float cosine = .02f)
        {
            if (count <= 0 || interval <= 0 || reach <= 0 || multiplier <= 0)
                throw new System.ArgumentException("Invalid spin profile");
            this.count = count;
            this.interval = interval;
            this.reach = reach;
            this.multiplier = multiplier;
            this.cosine = cosine;
            Heavy = heavy;
        }

        public override float MoveScale(Fighter f) => Heavy && f.Spin > 0 ? .52f : base.MoveScale(f);

        public override void Begin(Fighter f, IWeaponActions actions, float force)
        {
            f.Spin = count;
            f.SpinTime = 0;
            actions.Signal("spin", f.Pos, default, 0, f.Id);
        }

        public override void Spin(Fighter f, IWeaponActions actions)
        {
            actions.ArtStrike(f, reach, multiplier * (f.Empowered ? 1.5f : 1), WeaponShape.Circle);
            f.Spin--;
            f.SpinTime = f.AttackTime = interval;
        }
    }
}
