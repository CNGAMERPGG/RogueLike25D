using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public delegate void CombatCue(string kind, V from, V to = default, float value = 0, int owner = 0, int step = 0);

    // One wiring point per match. Modules receive only their own dependencies.
    public sealed class CombatRules
    {
        public DamageResolver Damage { get; }
        public EnemyEffects Effects { get; }
        public ElementReactions Reactions { get; }
        public PlayerVitals Vitals { get; }
        public HitResolver Hits { get; }

        public CombatRules(IReadOnlyList<Fighter> players, IReadOnlyList<Enemy> enemies,
            Func<int, int> roll, Func<V, V, bool> clear, CombatCue emit)
        {
            if (players == null || enemies == null || roll == null || clear == null || emit == null)
                throw new ArgumentException("Combat needs participants, a roll source, visibility and a cue sink");
            Damage = new DamageResolver(emit);
            Effects = new EnemyEffects(players, Damage, emit);
            Vitals = new PlayerVitals(emit);
            Reactions = new ElementReactions(enemies, clear, Damage, Effects, emit);
            Hits = new HitResolver(enemies, clear, roll, Damage, Effects, Vitals, Reactions, emit);
        }
    }

    internal static class CombatClock
    {
        internal const int Hz = 60;
        internal const float Step = 1f / Hz;
        internal static float Down(float value) => Math.Max(0, value - Step);
    }
}
