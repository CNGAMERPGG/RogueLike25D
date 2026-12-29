using System;
using System.Collections.Generic;
using static RogueLike25D.Moonwell.Skill;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        sealed class WaveCast
        {
            public Crescent Shape;
            public Fighter Source;
            public HashSet<int> Victims;
            public float Damage;
            public Action<Enemy> Contact;
            public Action<V> End;
        }
        readonly List<WaveCast> crescents = new List<WaveCast>();
        void LaunchWave(Fighter f, bool circle)
        {
            // Overlapping crescents from one spin may hit an enemy only once.
            var victims = new HashSet<int>();
            var dir = f.Aim;
            for (int i = 0; i < (circle ? 4 : 1); i++)
            {
                crescents.Add(new WaveCast
                {
                    Source = f,
                    Victims = victims,
                    Damage = f.StatValue(Stat.Attack) * (.42f + .135f * f.Rank(Waves)) + f.StatValue(Stat.Power) * .38f,
                    Shape = new Crescent
                    {
                        Owner = f.Id,
                        Origin = f.Pos,
                        Dir = dir,
                        Distance = 23,
                        Reach = 256,
                        FixedRadius = 43 + 4 * (f.Rank(Waves) - 1)
                    }
                });
                dir = new V(-dir.Y, dir.X);
            }
            Emit("wave", f.Pos, default, 0, f.Id);
        }
        void LaunchDraw(Fighter f, float power)
        {
            crescents.Add(new WaveCast
            {
                Source = f,
                Victims = new HashSet<int>(),
                Damage = (f.StatValue(Stat.Attack) * (1.05f + .25f * f.Rank(MoonDraw)) + f.StatValue(Stat.Power) * .4f) * (1 + 1.45f * power),
                Shape = new Crescent
                {
                    Owner = f.Id,
                    Origin = f.Pos,
                    Dir = f.Aim,
                    Distance = 12,
                    Reach = 110 + 158 * power
                }
            });
            f.AttackTime = .32f;
            f.Facing = f.Aim;
            Emit("slash", f.Pos, f.Pos + f.Aim * 90, 0, f.Id);
            Emit("wave", f.Pos, default, 0, f.Id);
        }
        void TickWaves()
        {
            for (int i = crescents.Count - 1; i >= 0; i--)
            {
                var wave = crescents[i];
                var shape = wave.Shape;
                float last = shape.Distance;
                shape.Distance = Math.Min(shape.Reach, last + (shape.Expanding ? 570 : 720) * Dt);
                wave.Shape = shape;
                foreach (var e in enemies)
                {
                    if (e.Hp <= 0 || wave.Victims.Contains(e.Id) || !shape.Touches(e.Pos, e.Radius, last) ||
                        !Court.Clear(shape.Origin, e.Pos)) continue;
                    wave.Victims.Add(e.Id);
                    if (wave.Contact != null) wave.Contact(e);
                    else combat.Hits.Resolve(wave.Source, e, wave.Damage, HitKind.Wave);
                }
                if (shape.Distance >= shape.Reach)
                {
                    crescents.RemoveAt(i);
                    wave.End?.Invoke(Court.Move(shape.Origin, shape.Dir * shape.Distance, 3, false));
                }
            }
        }

        void Fire(Enemy e, V direction, float damage)
        {
            shots.Add(new Shot { Id = AllocateId(), Pos = e.Pos, Dir = direction, Damage = damage, Life = 2.5f });
        }
        void TickShots()
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                var previous = s.Pos;
                s.Life -= Dt; s.Pos += s.Dir * (Dt * EnemyProfile.ProjectileSpeed);
                if (!Court.Open(s.Pos, 4)) s.Life = 0;
                if (s.Life > 0) foreach (var f in players)
                        if (f.Hp > 0 && (f.Pos - s.Pos).Length < 20) { combat.Vitals.Hurt(f, s.Damage, s.Dir); s.Life = 0; break; }
                // Physical targets take priority, even if a different player's
                // dodge origin overlaps this tick. An origin never consumes a shot.
                if (s.Life > 0)
                    foreach (var f in players)
                        if (f.WatchDodge && f.Dash > 0 && f.Hp > 0 &&
                            (f.DodgeOrigin - s.Pos).Length < 20 && (f.DodgeOrigin - previous).Dot(s.Dir) >= 0 &&
                            Court.Clear(s.Pos, f.DodgeOrigin))
                            combat.Vitals.DodgeOriginHit(f);
                if (s.Life <= 0) shots.RemoveAt(i); else shots[i] = s;
            }
        }
    }
}
