namespace RogueLike25D.Moonwell
{
    public enum WeaponShape { Cone, Circle, Pierce }

    // The host supplies the world effects. A weapon doesn't need a room, input buffer or enemy list.
    public interface IWeaponActions
    {
        CombatCue Signal { get; }
        void ArtStrike(Fighter f, float radius, float multiplier, WeaponShape shape);
        void Dash(Fighter f, V offset);
        void Push(Fighter f, Enemy e, V offset);
        void Drain(Fighter f, Enemy e, float points);
        void Shred(Enemy e, float seconds, float amount);
    }

    // Shared by all owners. Timers, charge and combo indices must stay on the fighter.
    public abstract class WeaponBehavior
    {
        public virtual bool Heavy => false;
        public virtual bool Lightning => false;
        public virtual float FuryGain => 8;
        public virtual float ConeCosine => .02f;
        public virtual float ArtDuration => .31f;
        public virtual float SweepStun => 0;
        public virtual float MoveScale(Fighter f) => f.AttackTime > 0 ? .68f : 1;
        public virtual float ConsumeFury(Fighter f)
        {
            if (!f.Empowered) return 1;
            f.Fury = 10 * f.Rank(Skill.Resolve);
            return 1.5f;
        }

        public abstract void Begin(Fighter f, IWeaponActions actions, float force);
        public virtual void OnArtHit(Fighter f, Enemy e, IWeaponActions actions, bool winding, float damage) { }
        public virtual void Spin(Fighter f, IWeaponActions actions) =>
            throw new System.InvalidOperationException("This weapon does not spin");
    }
}
