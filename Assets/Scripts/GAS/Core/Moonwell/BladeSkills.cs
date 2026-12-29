using System;
using static RogueLike25D.Moonwell.Skill;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        Enemy Target(Fighter f, float range, float cosine)
        {
            Enemy best = null;
            foreach (var e in enemies)
                if (InCone(f, e, range, cosine) && (best == null || (e.Pos - f.Pos).Length < (best.Pos - f.Pos).Length)) best = e;
            return best;
        }
        void Cast(Fighter f, int slot)
        {
            var id = f.Slots[slot];
            if (id == None) return;
            if (id == Parry && f.Counter > 0)
            {
                CancelBasic(f);
                f.Counter = 0; V old = f.Pos; DashTo(f, f.Aim * 140);
                CutLine(f, old, f.Pos, 1.6f + .36f * f.Rank(Parry)); return;
            }
            if (id == Shadow && f.Return > 0)
            {
                CancelBasic(f);
                f.Return = 0; V old = f.Pos; DashTo(f, f.Origin - old);
                CutLine(f, old, f.Pos, 1.1f + .27f * f.Rank(Shadow)); return;
            }
            if (id == Scale && f.Scale > 0) { CancelBasic(f); ReleaseScale(f); return; }
            if (f.Cd[slot] > 0) return;
            var target = Target(f, id == Hook ? 320 : 167, id == Shadow ? .05f : .76f);
            if (id == Shadow && target == null) { Emit("miss", f.Pos); return; }
            CancelBasic(f);
            f.FocusTime = 3; f.Cd[slot] = SkillCatalog.Get(id).Cooldown; Gain(f, 7);
            Emit("skill", f.Pos, f.Pos + f.Aim * 68, (int)id, f.Id);
            switch (id)
            {
                case Surge:
                    if (target == null) DashTo(f, f.Aim * 149);
                    else
                    {
                        DashTo(f, target.Pos - f.Pos - (target.Pos - f.Pos).Unit * 30);
                        Hit(f, target, Atk(f) * 1.38f); Push(f, target, f.Aim * 131);
                    }
                    break;
                case Parry: f.BeginGuard(slot, .85f); break;
                case Frost:
                    shots.RemoveAll(s => (s.Pos - f.Pos).Length <= 135);
                    foreach (var e in enemies)
                        if (InCone(f, e, 135, -1.1f))
                        {
                            Hit(f, e, MagicDamage(f) * (.85f + .22f * f.Rank(Frost)));
                            float freeze = .65f + .13f * f.Rank(Frost);
                            Interrupt(e, freeze, false);
                            if (!e.Boss && e.Hp > 0) e.Frozen = Math.Max(e.Frozen, freeze);
                        }
                    Emit("frost", f.Pos, default, 135, f.Id);
                    break;
                case Starfall:
                    V center = Court.Move(f.Pos, f.Aim * 128, 3, false);
                    zones.Add(new Zone { Owner = f, A = center, Life = .48f, Star = true });
                    Emit("star", center, default, 98, f.Id);
                    break;
                case Rally:
                    f.RallyTime = 5;
                    f.Shield = Math.Max(.5f, f.Shield); f.ShieldTime = Math.Max(5, f.ShieldTime);
                    Emit("guard", f.Pos);
                    break;
                case Thunder: f.Thunder = 6; break;
                case Waves: f.Waves = 6; break;
                case Hunt: f.Hunt = 3.5f + .6f * f.Rank(Hunt); break;
                case Hook:
                    if (target != null)
                    {
                        Emit("hook", f.Pos, target.Pos);
                        if (target.Boss) { DashTo(f, target.Pos - f.Pos - (target.Pos - f.Pos).Unit * 54); Interrupt(target, .2f, false); }
                        else
                        {
                            Push(f, target, f.Pos - target.Pos + (target.Pos - f.Pos).Unit * 42);
                            f.HookDelay = .19f; break;
                        }
                    }
                    else
                    {
                        var end = Court.Move(f.Pos, f.Aim * 318, 12, false);
                        Emit("hook", f.Pos, end);
                        if ((end - f.Pos).Length < 317) DashTo(f, end - f.Pos);
                    }
                    Swing(f, 96, 1 + .28f * f.Rank(Hook), true); Emit("quake", f.Pos, default, 96); break;
                case MoonDraw:
                case Draw: f.Charge = 0; f.ChargeSlot = slot; break;
                case Quake:
                    foreach (var e in enemies) if (InCone(f, e, 110, -1.1f))
                    { Shred(e, 4, .13f + .06f * f.Rank(Quake)); Hit(f, e, Atk(f) + Spell(f) * .35f); }
                    zones.Add(new Zone { Owner = f, A = f.Pos, Life = 4, Crack = true });
                    Emit("crack", f.Pos, default, 106); break;
                case Scale: f.Scale = 3; f.Stored = 0; break;
                case Shadow:
                    f.Origin = f.Pos; f.Return = 3;
                    DashTo(f, target.Pos - target.Dir * 43 - f.Pos);
                    Hit(f, target, Atk(f) * 1.2f, true, false, true);
                    Emit("cut", f.Pos, target.Pos); break;
            }
        }
        void ReleaseScale(Fighter f)
        {
            f.Scale = 0;
            foreach (var e in enemies) if (InCone(f, e, 133, -.12f)) Hit(f, e, 1.55f * Atk(f) + f.Stored);
            Emit("releaseScale", f.Pos, f.Pos + f.Aim * 133, f.Stored);
            f.Stored = 0; f.AttackTime = .32f; Emit("cut", f.Pos, f.Pos + f.Aim * 133);
        }
        void CutLine(Fighter f, V a, V b, float mult)
        {
            Emit("cut", a, b);
            foreach (var e in enemies)
            {
                var point = Court.Nearest(e.Pos, a, b);
                if ((e.Pos - point).Length <= e.Radius + 33 && Court.Clear(point, e.Pos)) Hit(f, e, Atk(f) * mult);
            }
            f.AttackTime = .27f;
        }
        void ReleaseDraw(Fighter f)
        {
            float power = Math.Min(1, f.Charge / .84f);
            var skill = f.Slots[f.ChargeSlot];
            f.ChargeSlot = -1; f.Charge = 0;
            if (skill == MoonDraw) { LaunchDraw(f, power); return; }
            var from = f.Pos; DashTo(f, f.Aim * (110 + 133 * power));
            bool reverse = enemies.Exists(e => e.Windup > 0 && (e.Pos - Court.Nearest(e.Pos, from, f.Pos)).Length < e.Radius + 33);
            CutLine(f, from, f.Pos, (1 + .25f * f.Rank(Draw)) * (1 + power));
            if (reverse) CutLine(f, f.Pos, from, .85f);
        }

        // Cache the visibility graph once per collision radius. Dynamic endpoints only need
        // a line-of-sight test to each visible corner, even for paths around both ponds.
        sealed class Navigation
        {
            readonly V[] nodes;
            readonly float[,] costs;
            readonly float radius;
            internal Navigation(float size)
            {
                radius = size;
                var corners = new System.Collections.Generic.List<V> { Court.Shrine };
                for (int k = 1; k < Court.Walls.Length; k++)
                {
                    var wall = Court.Walls[k];
                    V center = default;
                    foreach (var p in wall) center += p * (1f / wall.Length);
                    foreach (var p in wall)
                    {
                        var corner = p + (p - center).Unit * (radius * 1.4f + 6);
                        if (Court.Open(corner, radius)) corners.Add(corner);
                    }
                }
                nodes = corners.ToArray();
                int n = nodes.Length;
                costs = new float[n, n];
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < i; j++)
                        costs[i, j] = costs[j, i] = Court.Clear(nodes[i], nodes[j], radius) ? (nodes[i] - nodes[j]).Length : float.PositiveInfinity;
                for (int k = 0; k < n; k++)
                    for (int i = 0; i < n; i++)
                        for (int j = 0; j < n; j++) costs[i, j] = Math.Min(costs[i, j], costs[i, k] + costs[k, j]);
            }
            public V Next(V pos, V goal)
            {
                float best = float.PositiveInfinity;
                V result = goal;
                Span<float> tails = stackalloc float[nodes.Length];
                bool nearWall = !Court.Open(goal, radius);
                for (int j = 0; j < nodes.Length; j++)
                {
                    float distance = (nodes[j] - goal).Length;
                    tails[j] = Court.Clear(nodes[j], goal, nearWall ? 3 : radius) ? distance : 1000 + distance;
                }
                for (int i = 0; i < nodes.Length; i++)
                {
                    float start = (pos - nodes[i]).Length;
                    if (start < 4 || !Court.Clear(pos, nodes[i], radius)) continue;
                    for (int j = 0; j < nodes.Length; j++)
                    {
                        float sum = start + costs[i, j] + tails[j];
                        if (sum < best) { best = sum; result = nodes[i]; }
                    }
                }
                return result;
            }
        }
        static readonly Navigation HeroRoute = new Navigation(12), SmallRoute = new Navigation(15), BossRoute = new Navigation(37);
        public static V Waypoint(V pos, V goal, float radius)
        {
            if (Court.Clear(pos, goal, radius)) return goal;
            return (radius == 12 ? HeroRoute : radius == 15 ? SmallRoute : BossRoute).Next(pos, goal);
        }
        void Think(Enemy e)
        {
            e.FlinchLock = Down(e.FlinchLock); e.Flash = Down(e.Flash); e.Shock = Down(e.Shock); e.Stun = Down(e.Stun);
            if (e.Air > 0 && (e.Air = Down(e.Air)) == 0) Emit("land", e.Pos);
            e.Paralyzed = Down(e.Paralyzed);
            if (e.Frozen > 0 && (e.Frozen = Down(e.Frozen)) == 0) Emit("thaw", e.Pos);
            e.ArmorTime = Down(e.ArmorTime); if (e.ArmorTime <= 0) e.Shred = 0;
            if (e.Bleed > 0)
            {
                e.Bleed = Down(e.Bleed); e.BleedTick -= Dt;
                if (e.BleedTick <= 0)
                {
                    e.BleedTick = .5f;
                    var source = players.Find(p => p.Id == e.BleedOwner);
                    if (source != null) Damage(source, e, e.Stacks * e.BleedDamage);
                }
                if (e.Bleed <= 0) { e.Stacks = 0; e.BleedDamage = 0; }
            }
            e.Moving = false;
            if (e.Hp <= 0) return;
            e.ContactLock = Down(e.ContactLock);
            if (e.Travel > 0) { TickTravel(e); return; }
            if (e.Stun > 0) return;
            Act(e);
        }
        void TickShots()
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i]; s.Life -= Dt; s.Pos += s.Dir * (Dt * 285);
                if (!Court.Open(s.Pos, 4)) s.Life = 0;
                if (s.Life > 0) foreach (var f in players)
                    if (f.Hp > 0 && (f.Pos - s.Pos).Length < 20) { Hurt(f, s.Damage, s.Dir); s.Life = 0; break; }
                if (s.Life <= 0) shots.RemoveAt(i); else shots[i] = s;
            }
        }
    }
}
