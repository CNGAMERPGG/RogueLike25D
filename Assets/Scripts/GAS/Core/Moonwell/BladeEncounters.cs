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
                    Damage = f.StatValue(Stat.Attack) * (.42f + .135f * f.Rank(Waves)) + f.StatValue(Stat.Power) * .38f,
                    Shape = new Crescent
                    {
                        Owner = f.Id, Origin = f.Pos, Dir = dir, Distance = 23, Reach = 256,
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
                    Owner = f.Id, Origin = f.Pos, Dir = f.Aim, Distance = 12, Reach = 110 + 158 * power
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
                    combat.Hits.Resolve(wave.Source, e, wave.Damage, HitKind.Wave);
                }
                if (shape.Distance >= shape.Reach) crescents.RemoveAt(i);
            }
        }

        static readonly Pattern[][] BossPlan ={
            new[]{Pattern.Thrust,Pattern.Sweep,Pattern.Nova},
            new[]{Pattern.Thrust,Pattern.Thrust,Pattern.Barrage,Pattern.Rain},
            new[]{Pattern.Thrust,Pattern.Sweep,Pattern.Nova,Pattern.Rain}
        };
        static V Ray(float theta) => new V((float)Math.Cos(theta), (float)Math.Sin(theta));

        void Prepare(Enemy e, Fighter target, float distance, bool allyAttacking)
        {
            Pattern next;
            var m = observed[target.Id];
            if (e.Boss)
            {
                if (e.Chain != e.PhaseNumber) { e.Cycle = 0; e.Chain = e.PhaseNumber; }
                var plan = BossPlan[e.Chain - 1];
                next = plan[e.Cycle % plan.Length];
                if (e.Chain < 3 && (next == Pattern.Sweep || next == Pattern.Nova) && distance > e.SweepRadius)
                    next = Pattern.Thrust;
            }
            else if (e.Ranged)
            {
                bool freeRain = !enemies.Exists(x => x != e && x.Windup > 0 && x.Attack == Pattern.Rain);
                bool trap = e.Stage >= 4 && allyAttacking || e.Stage >= 6 && m.Still > .8f;
                next = e.Stage >= 2 && freeRain && e.Attack != Pattern.Rain && (e.Cycle % 3 == 2 || trap) ? Pattern.Rain :
                     e.Stage >= 3 && distance < 249 && e.Cycle % 3 == 1 ? Pattern.Fan : Pattern.Bolt;
            }
            else
            {
                next = e.Retaliate || e.FollowUp ? Pattern.Sweep :
                      e.Stage >= 3 && distance < 101 && e.Cycle % 4 == 3 ? Pattern.Heavy :
                      distance > e.SweepRadius || distance > 55 && e.Cycle % 2 == 0 ? Pattern.Thrust : Pattern.Sweep;
            }
            e.Cycle++;
            e.Attack = next;
            e.Retaliate = e.FollowUp = false;
            if (e.Stage == 6 && !e.Ranged && (e.Boss ? e.Chain == 3 && next == Pattern.Thrust :
                e.DefenseCd <= 0 && Roll(100) < 10 + Math.Min(36, m.Reaction * 16)))
            {
                e.Feint = .32f; e.DefenseCd = 3.5f;
                Emit("feint", e.Pos); return;
            }
            AimAttack(e, target, next);
        }

        void AimAttack(Enemy e, Fighter target, Pattern next)
        {
            var m = observed[target.Id];
            bool projectile = next == Pattern.Bolt || next == Pattern.Fan;
            var point = Predict(e, target, m, projectile ? .23f + (e.Pos - target.Pos).Length / 285 : .48f);
            if (!projectile && next != Pattern.Thrust) point = target.Pos;
            var dir = (point - e.Pos).Unit;
            if (dir.Length > .1f) e.Dir = dir;
            e.Origin = e.Pos;
            e.Windup = e.Tell;
            e.Marks = Array.Empty<V>();
            e.Aim = Court.Move(e.Pos, e.Dir * e.Range, 3, false);
            if (next == Pattern.Rain)
            {
                int count = e.Boss ? 7 : 4;
                e.Marks = new V[count];
                V center = Predict(e, target, m, .52f);
                if (e.Stage >= 4 && !e.Boss)
                {
                    var threat = enemies.Find(a => a.Hp > 0 && !a.Ranged && Committed(a) && a.Target == target.Id);
                    if (threat != null) center = Court.Move(target.Pos, (target.Pos - threat.Pos).Unit * 61, 12, false);
                }
                e.Marks[0] = center;
                // Keep a reachable dodge lane even when the player is close to a wall.
                float radius = e.Boss ? 118 : 91;
                V escape = target.Pos;
                for (int i = 0; i < 12; i++)
                {
                    var test = Court.Move(target.Pos, Ray(i * .523599f) * radius, 12, false);
                    if ((test - center).Length > (escape - center).Length) escape = test;
                }
                for (int i = 1; i < count; i++)
                {
                    for (int attempt = 0; attempt < 12; attempt++)
                    {
                        var radial = Ray(.81f * e.Cycle + 6.2831853f * (i - 1) / (count - 1) + attempt * .52f);
                        var mark = Court.Move(center, radial * radius, 8, false);
                        if ((mark - escape).Length < e.ImpactRadius + 17) continue;
                        bool overlap = false;
                        for (int j = 0; j < i; j++) if ((mark - e.Marks[j]).Length < e.ImpactRadius) overlap = true;
                        if (overlap) continue;
                        e.Marks[i] = mark; break;
                    }
                    if (e.Marks[i].Length < 1) { Array.Resize(ref e.Marks, i); break; }
                }
            }
            // Stagger overlapping telegraphs if together they would leave no reachable exit.
            if (!projectile && !e.Boss && enemies.Exists(a => a != e && a.Windup > 0 && a.Target == target.Id) &&
               !EscapeAvailable(target, e.Tell))
            {
                e.Windup = 0; e.Marks = Array.Empty<V>(); e.Cooldown = .31f; e.Intent = Intent.Recover;
                return;
            }
            if (!projectile) Emit("warn", e.Pos, e.Aim);
        }

        bool EscapeAvailable(Fighter f, float time)
        {
            float reach = f.StatValue(Stat.Speed) * time;
            for (int i = 0; i < 16; i++)
            {
                var point = Court.Move(f.Pos, Ray(i * .392699f) * reach, 12, false);
                bool safe = true;
                foreach (var a in enemies)
                {
                    if (a.Windup <= 0 || a.Hp <= 0) continue;
                    var d = point - a.Pos;
                    switch (a.Attack)
                    {
                        case Pattern.Rain:
                            foreach (var mark in a.Marks) if ((point - mark).Length <= a.ImpactRadius + 8) safe = false;
                            break;
                        case Pattern.Thrust:
                            if ((Court.Nearest(point, a.Pos, a.Aim) - point).Length <= a.Width + 8) safe = false;
                            break;
                        case Pattern.Sweep:
                        case Pattern.Heavy:
                            if (d.Length < a.SweepRadius + 8 && d.Unit.Dot(a.Dir) > Math.Cos(a.HalfAngle + .1f)) safe = false;
                            break;
                    }
                }
                if (safe) return true;
            }
            return false;
        }
        void Fire(Enemy e, V direction, float damage)
        {
            shots.Add(new Shot { Id = nextId++, Pos = e.Pos, Dir = direction, Damage = damage, Life = 2.5f });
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
                        combat.Vitals.Hurt(f, e.Damage, e.Dir);
                    }
                }
            }
        }
        void Release(Enemy e)
        {
            e.Decide = 0; e.Intent = Intent.Recover;
            e.Strike = e.Boss ? .24f : e.Ranged ? .32f : .52f;
            e.Cooldown = e.Ranged ? 1.63f : 1.03f;
            if (e.Boss)
            {
                e.Cooldown = e.Chain == 3 ? .27f : e.Chain == 2 ? .38f : .54f;
                if (e.Chain == 3 && e.Attack == Pattern.Rain)
                {
                    e.Vulnerable = 1.65f; e.Cooldown = 1.65f;
                    Emit("breakGuard", e.Pos);
                }
            }
            else if (!e.Ranged && e.Stage >= 5 && e.Attack == Pattern.Thrust)
            {
                e.FollowUp = true; e.Cooldown = .32f; e.Strike = .25f;
            }
            switch (e.Attack)
            {
                case Pattern.Thrust:
                    e.ContactLock = .94f;
                    var end = Court.Move(e.Pos, e.Dir * (e.Range - (e.Boss ? 58 : 37)), e.Radius, false);
                    Travel(e, end, e.Boss ? .32f : .22f, false);
                    Emit("stab", e.Pos, e.Aim);
                    TickTravel(e);
                    break;
                case Pattern.Heavy:
                case Pattern.Sweep:
                case Pattern.Nova:
                    bool radial = e.Attack == Pattern.Nova;
                    foreach (var f in players)
                    {
                        var d = f.Pos - e.Pos;
                        if (d.Length <= e.SweepRadius && (radial || d.Length < 1 || d.Unit.Dot(e.Dir) >= Math.Cos(e.HalfAngle)) &&
                            Court.Clear(e.Pos, f.Pos)) combat.Vitals.Hurt(f, e.Boss ? (radial ? 2 : 1) : e.Attack == Pattern.Heavy ? 1 : .5f, d);
                    }
                    Emit(radial ? "nova" : "sweep", e.Pos, e.Pos + e.Dir, e.SweepRadius);
                    break;
                case Pattern.Rain:
                    foreach (var mark in e.Marks)
                    {
                        Emit("impact", mark, default, e.ImpactRadius);
                        foreach (var f in players)
                            if ((f.Pos - mark).Length <= e.ImpactRadius && Court.Clear(mark, f.Pos)) combat.Vitals.Hurt(f, e.Boss ? 1.5f : 1, (f.Pos - mark).Length < 1 ? f.Pos - e.Pos : f.Pos - mark);
                    }
                    e.Marks = Array.Empty<V>();
                    break;
                case Pattern.Fan:
                    for (int i = -1; i <= 1; i++) Fire(e, (e.Dir + Side(e.Dir) * (.31f * i)).Unit, .5f);
                    Emit("orb", e.Pos); break;
                case Pattern.Barrage:
                    for (int i = 0; i < 18; i++) Fire(e, Ray(.4f * e.Cycle + i * 6.2831853f / 18), 1);
                    Emit("orb", e.Pos);
                    break;
                default:
                    Fire(e, e.Dir, .5f); Emit("orb", e.Pos); break;
            }
        }
    }
}
