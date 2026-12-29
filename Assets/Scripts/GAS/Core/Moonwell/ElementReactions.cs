using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    // Secondary damage terminates at DamageResolver. It never enters HitResolver recursively.
    public sealed class ElementReactions
    {
        readonly IReadOnlyList<Enemy> enemies;
        readonly Func<V, V, bool> clear;
        readonly DamageResolver damage;
        readonly EnemyEffects effects;
        readonly CombatCue emit;

        public ElementReactions(IReadOnlyList<Enemy> enemies, Func<V, V, bool> clear,
            DamageResolver damage, EnemyEffects effects, CombatCue emit)
        {
            this.enemies = enemies;
            this.clear = clear;
            this.damage = damage;
            this.effects = effects;
            this.emit = emit;
        }

        // A pure lightning hit can come from any class. It ignores weapon and passive selection.
        public void Strike(Fighter source, Enemy target, float power)
        {
            if (target.Hp <= 0 || power <= 0) return;
            damage.Apply(source, target, power);
            emit("bolt", source.Pos, target.Pos, (int)BoltStyle.Strike, source.Id);
            if (target.Stacks == 0 || target.Shock > 0) return;

            target.Shock = .8f;
            effects.Paralyze(target, .36f);
            emit("conduct", target.Pos);
            var next = NearestNeighbor(target, 148);
            if (next == null) return;
            emit("bolt", target.Pos, next.Pos, (int)BoltStyle.Conduct, source.Id);
            damage.Apply(source, next, power * 1.45f);
        }

        Enemy NearestNeighbor(Enemy target, float best)
        {
            Enemy next = null;
            for (int i = 0; i < enemies.Count; i++)
            {
                var candidate = enemies[i];
                if (candidate == target || candidate.Hp <= 0) continue;
                float dist = (candidate.Pos - target.Pos).Length;
                if (dist >= best || !clear(candidate.Pos, target.Pos)) continue;
                best = dist;
                next = candidate;
            }
            return next;
        }

        public void Fork(Fighter source, Enemy origin, float power)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                var other = enemies[i];
                if (other == origin || other.Hp <= 0 || (other.Pos - origin.Pos).Length >= 110 ||
                    !clear(other.Pos, origin.Pos)) continue;
                damage.Apply(source, other, power);
                emit("bolt", origin.Pos, other.Pos, (int)BoltStyle.Fork, source.Id);
            }
        }
    }
}
