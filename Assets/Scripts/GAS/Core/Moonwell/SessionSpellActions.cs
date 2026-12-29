using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        readonly ISpellActions spellActions;

        // One adapter per authoritative session. Queries preserve simulation order, including crit rolls.
        sealed class SessionSpellActions : ISpellActions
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

            public void SpellHit(int owner, int target, float damage)
            {
                foreach (var f in host.players)
                    if (f.Id == owner) { host.Hit(f, Find(target), damage); return; }
                throw new ArgumentException("Unknown spell owner " + owner);
            }

            public void Freeze(int target, float seconds)
            {
                var e = Find(target);
                host.Interrupt(e, seconds, false);
                if (e.Hp > 0 && !e.Boss) e.Frozen = Math.Max(e.Frozen, seconds);
            }

            public void Pulse(AreaPulse pulse) => host.cues.Add(new Cue {
                Kind = Cue.Area, Source = pulse.Source, Owner = pulse.Owner, Tick = host.tick,
                From = pulse.Center, Value = pulse.Radius
            });
        }
    }
}
