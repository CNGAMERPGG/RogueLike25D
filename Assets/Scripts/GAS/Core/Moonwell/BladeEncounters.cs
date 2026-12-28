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
                    Damage = Atk(f) * (.42f + .135f * f.Rank(Waves)) + Spell(f) * .38f,
                    Shape = new Crescent { Owner = f.Id, Origin = f.Pos, Dir = dir }
                });
                dir = new V(-dir.Y, dir.X);
            }
            Emit("wave", f.Pos, default, 0, f.Id);
        }
        void TickWaves()
        {
            for (int i = crescents.Count - 1; i >= 0; i--)
            {
                var wave = crescents[i];
                var shape = wave.Shape;
                float last = shape.Radius;
                shape.Radius = Math.Min(Crescent.Max, last + 720 * Dt);
                wave.Shape = shape;
                foreach (var e in enemies)
                {
                    var d = e.Pos - shape.Origin;
                    float distance = d.Length;
                    if (e.Hp <= 0 || wave.Victims.Contains(e.Id) || distance > shape.Radius + e.Radius ||
                       distance < last - e.Radius || (distance > e.Radius && d.Unit.Dot(shape.Dir) < Math.Cos(Crescent.HalfAngle)) ||
                       !Court.Clear(shape.Origin, e.Pos)) continue;
                    wave.Victims.Add(e.Id);
                    Hit(wave.Source, e, wave.Damage, false, true);
                }
                if (shape.Radius >= Crescent.Max) crescents.RemoveAt(i);
            }
        }

        static readonly Pattern[] BossCycle = { Pattern.Thrust, Pattern.Sweep, Pattern.Rain, Pattern.Barrage, Pattern.Nova, Pattern.Sweep };
        static V Ray(float theta) => new V((float)Math.Cos(theta), (float)Math.Sin(theta));
        void Prepare(Enemy e, Fighter target, float distance)
        {
            var next = e.Boss ? BossCycle[e.Cycle % BossCycle.Length] :
                e.Ranged ? (e.Cycle % 3 == 2 ? Pattern.Rain : Pattern.Bolt) :
                e.Cycle % 2 == 0 ? Pattern.Thrust : Pattern.Sweep;
            if (e.Boss && (next == Pattern.Sweep || next == Pattern.Nova) && distance > e.SweepRadius)
                next = distance < e.Range ? Pattern.Thrust : Pattern.Rain;
            e.Attack = next;
            e.Cycle++;
            e.Origin = e.Pos;
            e.Windup = e.Tell;
            e.Marks = Array.Empty<V>();
            e.Aim = Court.Move(e.Pos, e.Dir * e.Range, 3, false);
            if (next == Pattern.Rain)
            {
                int count = e.Boss ? 7 : 4;
                e.Marks = new V[count];
                e.Marks[0] = target.Pos;
                for (int i = 1; i < count; i++)
                {
                    var dir = Ray(.81f * e.Cycle + 6.2831853f * (i - 1) / (count - 1));
                    e.Marks[i] = Court.Move(target.Pos, dir * (e.Boss ? 137 : 98), 8, false);
                }
            }
            if (next != Pattern.Bolt) Emit("warn", e.Pos, e.Aim);
        }

        void Fire(Enemy e, V direction, float factor)
        {
            shots.Add(new Shot { Id = nextId++, Pos = e.Pos, Dir = direction, Damage = e.Damage * factor, Life = 2.5f });
        }
        static void Travel(Enemy e, V end, float duration, bool pushed)
        {
            e.Start = e.Pos; e.End = end; e.Travel = e.TravelMax = duration; e.Pushed = pushed; e.Contacts = 0;
        }
        void TickTravel(Enemy e)
        {
            var old = e.Pos;
            e.Travel = Down(e.Travel);
            float t = 1 - e.Travel / e.TravelMax;
            if (e.Pushed) t = 1 - (1 - t) * (1 - t);
            e.Pos = e.Start + (e.End - e.Start) * t;
            e.Moving = true;
            if (!e.Pushed)
            {
                // The weapon tip sweeps the full telegraphed lane as the guard advances.
                var tip = e.Pos + e.Dir * (e.Boss ? 58 : 37);
                for (int i = 0; i < players.Count; i++)
                {
                    var f = players[i];
                    if ((e.Contacts & (1 << i)) != 0 || f.Hp <= 0) continue;
                    if ((Court.Nearest(f.Pos, old, tip) - f.Pos).Length <= e.Width && Court.Clear(e.Pos, f.Pos))
                    {
                        e.Contacts |= 1 << i;
                        Hurt(f, e.Damage);
                    }
                }
            }
        }
        void Release(Enemy e)
        {
            e.Strike = e.Boss ? .29f : .35f;
            e.Cooldown = e.Boss ? (e.Hp < e.HpMax * .45f ? .32f : .46f) : e.Ranged ? 1.92f : 1.03f;
            switch (e.Attack)
            {
                case Pattern.Thrust:
                    var end = Court.Move(e.Pos, e.Dir * (e.Range - (e.Boss ? 58 : 37)), e.Radius, false);
                    Travel(e, end, e.Boss ? .32f : .22f, false);
                    Emit("stab", e.Pos, e.Aim);
                    TickTravel(e);
                    break;
                case Pattern.Sweep:
                case Pattern.Nova:
                    bool radial = e.Attack == Pattern.Nova;
                    foreach (var f in players)
                    {
                        var d = f.Pos - e.Pos;
                        if (d.Length <= e.SweepRadius && (radial || d.Length < 1 || d.Unit.Dot(e.Dir) >= Math.Cos(e.HalfAngle)) &&
                            Court.Clear(e.Pos, f.Pos)) Hurt(f, e.Damage * (radial ? 1.15f : .95f));
                    }
                    Emit(radial ? "nova" : "sweep", e.Pos, e.Pos + e.Dir, e.SweepRadius);
                    break;
                case Pattern.Rain:
                    foreach (var mark in e.Marks)
                    {
                        Emit("impact", mark, default, e.ImpactRadius);
                        foreach (var f in players)
                            if ((f.Pos - mark).Length <= e.ImpactRadius && Court.Clear(mark, f.Pos)) Hurt(f, e.Damage * 1.12f);
                    }
                    e.Marks = Array.Empty<V>();
                    break;
                case Pattern.Barrage:
                    for (int i = 0; i < 18; i++) Fire(e, Ray(.4f * e.Cycle + i * 6.2831853f / 18), .64f);
                    Emit("orb", e.Pos);
                    break;
                default:
                    Fire(e, e.Dir, 1); Emit("orb", e.Pos); break;
            }
        }
    }
}
