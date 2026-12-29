using System;
using System.Collections.Generic;
using static RogueLike25D.Moonwell.EnemyTactics;
using static RogueLike25D.Moonwell.CombatClock;

namespace RogueLike25D.Moonwell
{
    // Owns telegraphs, escape checks and attack execution. No room or input state.
    internal sealed class EnemyAttacks
    {
        readonly IReadOnlyList<Fighter> players;
        readonly List<Enemy> enemies;
        readonly PlayerVitals vitals;
        readonly Func<int, int> Roll;
        readonly CombatCue Emit;
        readonly Action<Enemy, V, float> Fire;

        internal EnemyAttacks(IReadOnlyList<Fighter> players, List<Enemy> enemies, PlayerVitals vitals,
            Func<int, int> roll, CombatCue emit, Action<Enemy, V, float> fire)
        {
            this.players = players;
            this.enemies = enemies;
            this.vitals = vitals;
            Roll = roll;
            Emit = emit;
            Fire = fire;
        }

        static V Ray(float theta) => new V((float)Math.Cos(theta), (float)Math.Sin(theta));

        internal void Prepare(Enemy e, Fighter target, float distance, bool allyAttacking, EnemyTactics.Memory m)
        {
            bool rainPending = e.Ranged && enemies.Exists(x => x != e && x.Windup > 0 && x.Attack == Pattern.Rain);
            var next = EnemyPatterns.Select(e, distance, allyAttacking, m.Still, rainPending);
            if (e.Boss && e.Chain != e.PhaseNumber) { e.Cycle = 0; e.Chain = e.PhaseNumber; }
            e.Cycle++;
            e.Attack = next;
            e.Retaliate = e.FollowUp = false;
            if (e.Stage == 6 && !e.Ranged && (e.Boss ? e.Chain == 3 && next == Pattern.Thrust :
                e.DefenseCd <= 0 && Roll(100) < 10 + Math.Min(36, m.Reaction * 16)))
            {
                e.Feint = .32f; e.DefenseCd = 3.5f;
                Emit("feint", e.Pos); return;
            }
            AimAttack(e, target, next, m);
        }

        static EnemyShotPath[] PlanShots(Enemy e)
        {
            int count = e.Attack == Pattern.Bolt ? 1 : e.Attack == Pattern.Fan ? 3 :
                e.Attack == Pattern.Barrage ? 18 : 0;
            if (count == 0) return Array.Empty<EnemyShotPath>();
            var paths = new EnemyShotPath[count];
            for (int i = 0; i < count; i++)
            {
                var dir = e.Dir;
                if (e.Attack == Pattern.Fan) dir = (dir + Side(dir) * (.31f * (i - 1))).Unit;
                if (e.Attack == Pattern.Barrage) dir = Ray(.4f * e.Cycle + i * 6.2831853f / count);
                paths[i] = new EnemyShotPath(e.Pos, dir);
            }
            return paths;
        }

        internal void AimAttack(Enemy e, Fighter target, Pattern next, EnemyTactics.Memory m)
        {
            e.Attack = next;
            bool projectile = next == Pattern.Bolt || next == Pattern.Fan;
            var point = Predict(e, target, m, projectile ? e.Tell + (e.Pos - target.Pos).Length / EnemyProfile.ProjectileSpeed : .48f);
            if (!projectile && next != Pattern.Thrust) point = target.Pos;
            var dir = (point - e.Pos).Unit;
            if (dir.Length > .1f) e.Dir = dir;
            e.Origin = e.Pos;
            e.Windup = e.Tell;
            e.Marks = Array.Empty<V>();
            e.ShotPaths = PlanShots(e);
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
            Emit("warn", e.Pos, e.Aim);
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
        internal static void Travel(Enemy e, V end, float duration, bool pushed)
        {
            e.Start = e.Pos; e.End = end; e.Travel = e.TravelMax = duration; e.Pushed = pushed; e.Contacts = 0;
        }
        // Only a hit the player actually avoided counts. Use the same geometry
        // and occlusion as damage, without spending an attack on the old position.
        static bool Watching(Fighter f) => f.WatchDodge && f.Dash > 0 && f.Hp > 0;
        static bool InThrust(Enemy e, V from, V tip, V point) =>
            (Court.Nearest(point, from, tip) - point).Length <= e.Width && Court.Clear(e.Pos, point);
        static bool InSweep(Enemy e, bool radial, V point)
        {
            V d = point - e.Pos;
            return d.Length <= e.SweepRadius && (radial || d.Length < 1 || d.Unit.Dot(e.Dir) >= Math.Cos(e.HalfAngle))
                && Court.Clear(e.Pos, point);
        }
        static bool InRain(Enemy e, V mark, V point) =>
            (point - mark).Length <= e.ImpactRadius && Court.Clear(mark, point);

        internal void TickTravel(Enemy e)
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
                    if (InThrust(e, old, tip, f.Pos))
                    {
                        e.Contacts |= 1 << i;
                        vitals.Hurt(f, e.Damage, e.Dir);
                    }
                    else if (Watching(f) && InThrust(e, old, tip, f.DodgeOrigin))
                        vitals.DodgeOriginHit(f);
                }
            }
        }
        internal void Release(Enemy e)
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
                        if (InSweep(e, radial, f.Pos))
                            vitals.Hurt(f, e.Boss ? (radial ? 2 : 1) : e.Attack == Pattern.Heavy ? 1 : .5f, f.Pos - e.Pos);
                        else if (Watching(f) && InSweep(e, radial, f.DodgeOrigin))
                            vitals.DodgeOriginHit(f);
                    }
                    Emit(radial ? "nova" : "sweep", e.Pos, e.Pos + e.Dir, e.SweepRadius);
                    break;
                case Pattern.Rain:
                    foreach (var mark in e.Marks)
                    {
                        Emit("impact", mark, default, e.ImpactRadius);
                        foreach (var f in players)
                        {
                            if (InRain(e, mark, f.Pos))
                                vitals.Hurt(f, e.Boss ? 1.5f : 1, (f.Pos - mark).Length < 1 ? f.Pos - e.Pos : f.Pos - mark);
                            else if (Watching(f) && InRain(e, mark, f.DodgeOrigin))
                                vitals.DodgeOriginHit(f);
                        }
                    }
                    e.Marks = Array.Empty<V>();
                    break;
                case Pattern.Bolt:
                case Pattern.Fan:
                case Pattern.Barrage:
                    e.AnchorShots();
                    foreach (var path in e.ShotPaths)
                        Fire(e, path.Direction, e.Attack == Pattern.Barrage ? 1 : .5f);
                    e.ShotPaths = Array.Empty<EnemyShotPath>();
                    Emit("orb", e.Pos);
                    break;
            }
        }
    }
}
