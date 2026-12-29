using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        readonly ISpellActions spellActions;

        // One adapter per authoritative session. Queries preserve simulation order, including crit rolls.
        sealed class SessionSpellActions : ISpellActions, IElementActions
        {
            readonly BladeSession host;
            internal SessionSpellActions(BladeSession host) { this.host = host; }

            public void ClearProjectiles(V center, float radius) =>
                host.shots.RemoveAll(s => (s.Pos - center).Length <= radius);

            public IEnumerable<int> VisibleEnemies(V center, float radius)
            {
                foreach (var e in host.enemies)
                    if (e.Hp > 0 && (e.Pos - center).Length <= radius + e.Radius && Court.Clear(center, e.Pos))
                        yield return e.Id;
            }

            Enemy Find(int id)
            {
                foreach (var e in host.enemies) if (e.Id == id) return e;
                throw new ArgumentException("Unknown spell target " + id);
            }

            Fighter Owner(int id)
            {
                foreach (var f in host.players) if (f.Id == id) return f;
                throw new ArgumentException("Unknown spell owner " + id);
            }

            public void SpellHit(int owner, int target, float damage) =>
                host.combat.Hits.Resolve(Owner(owner), Find(target), damage, HitKind.Spell);

            public void ApplyBleed(int owner, int target, int rank)
            {
                var e = Find(target);
                if (e.Hp > 0) EnemyEffects.ApplyBleed(Owner(owner), e, rank);
            }

            public void Strike(int owner, int target, float power) =>
                host.combat.Reactions.Strike(Owner(owner), Find(target), power);

            public void Shred(int target, float seconds, float amount)
            {
                var e = Find(target);
                if (e.Hp > 0) host.combat.Effects.Shred(e, seconds, amount);
            }

            public void Freeze(int target, float seconds) => host.combat.Effects.Freeze(Find(target), seconds);

            public void Pulse(AreaPulse pulse) => host.cues.Add(new Cue {
                Kind = Cue.Area, Source = pulse.Source, Owner = pulse.Owner, Tick = host.tick,
                From = pulse.Center, Value = pulse.Radius
            });
        }
    }
}
