using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    // Value-only input. A skill cannot retain a mutable Fighter, Enemy list or Unity object.
    public readonly struct SpellCast
    {
        public readonly int Owner, Rank;
        public readonly V Origin;
        public readonly float MagicDamage;
        public SpellCast(int owner, V origin, int rank, float magicDamage)
        {
            Owner = owner; Origin = origin; Rank = rank; MagicDamage = magicDamage;
        }
    }

    public interface IControlEffects
    {
        void Freeze(int target, float seconds);
    }

    // Separate capability so spells and test doubles that don't use elements stay unchanged.
    public interface IElementActions
    {
        void ApplyBleed(int owner, int target, int rank);
        void Strike(int owner, int target, float power);
        void Shred(int target, float seconds, float amount);
    }

    public interface ISpellActions : IControlEffects
    {
        void ClearProjectiles(V center, float radius);
        IEnumerable<int> VisibleEnemies(V center, float radius);
        void SpellHit(int owner, int target, float damage);
        void Pulse(AreaPulse pulse);
    }

    public delegate void SpellAction(SpellCast cast, ISpellActions actions);

    public readonly struct AreaPulse
    {
        public readonly Skill Source;
        public readonly int Owner;
        public readonly V Center;
        public readonly float Radius;
        public AreaPulse(Skill source, int owner, V center, float radius)
        {
            Source = source; Owner = owner; Center = center; Radius = radius;
        }
    }
}
