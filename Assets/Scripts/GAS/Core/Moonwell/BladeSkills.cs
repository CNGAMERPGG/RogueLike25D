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
                f.Counter = 0; V old = f.Pos; DashTo(f, f.Aim * 140);
                CutLine(f, old, f.Pos, 1.6f + .36f * f.Rank(Parry)); return;
            }
            if (id == Shadow && f.Return > 0)
            {
                f.Return = 0; V old = f.Pos; DashTo(f, f.Origin - old);
                CutLine(f, old, f.Pos, 1.1f + .27f * f.Rank(Shadow)); return;
            }
            if (id == Scale && f.Scale > 0) { ReleaseScale(f); return; }
            if (f.Cd[slot] > 0) return;
            var target = Target(f, id == Hook ? 320 : 167, id == Shadow ? .05f : .76f);
            if (id == Shadow && target == null) { Emit("miss", f.Pos); return; }
            f.Cd[slot] = Blades.Cooldown[(int)id]; Gain(f, 7);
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
                case Parry: f.Guard = .85f; break;
                case Thunder: f.Thunder = 6; break;
                case Waves: f.Waves = 6; break;
                case Hunt: f.Hunt = 3.5f + .6f * f.Rank(Hunt); break;
                case Hook:
                    if (target != null)
                    {
                        Emit("hook", f.Pos, target.Pos);
                        if (target.Boss) { DashTo(f, target.Pos - f.Pos - (target.Pos - f.Pos).Unit * 54); Interrupt(target, .2f, false); }
                        else Push(f, target, f.Pos - target.Pos + (target.Pos - f.Pos).Unit * 42);
                    }
                    else
                    {
                        var end = Court.Move(f.Pos, f.Aim * 318, 12, false);
                        Emit("hook", f.Pos, end);
                        if ((end - f.Pos).Length < 317) DashTo(f, end - f.Pos);
                    }
                    Swing(f, 96, 1 + .28f * f.Rank(Hook), true); Emit("quake", f.Pos, default, 96); break;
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
            var from = f.Pos; DashTo(f, f.Aim * (110 + 133 * power)); f.ChargeSlot = -1; f.Charge = 0;
            bool reverse = enemies.Exists(e => e.Windup > 0 && (e.Pos - Court.Nearest(e.Pos, from, f.Pos)).Length < e.Radius + 33);
            CutLine(f, from, f.Pos, (1 + .25f * f.Rank(Draw)) * (1 + power));
            if (reverse) CutLine(f, f.Pos, from, .85f);
        }

        void Hurt(Fighter f, float damage)
        {
            if (f.Hp <= 0) return;
            if (f.Guard > 0 || f.Dash > 0)
            {
                if (f.Guard > 0) { f.Counter = 1.45f; f.Guard = 0; }
                if (f.Dash > 0) f.Fast = 3;
                f.ReadyStrike = f.Rank(Riposte) > 0;
                f.Debt = Math.Max(0, f.Debt - 7 - 7 * f.Rank(Delay)); Gain(f, 20);
                Emit("guard", f.Pos, default, 0, f.Id); return;
            }
            if (f.HitFlash > 0) return;
            damage *= 100 / (100 + f.Stats[2]);
            if (f.Scale > 0)
            {
                f.Stored = Math.Min(42 + 24 * f.Rank(Scale), f.Stored + damage * .55f);
                damage *= .45f;
            }
            float absorbed = Math.Min(damage, f.Shield); damage -= absorbed; f.Shield -= absorbed;
            if (f.Rank(Delay) > 0) { f.Debt += damage * .35f; f.DebtTime = 3; damage *= .65f; }
            f.Hp = Math.Max(0, f.Hp - damage); f.HitFlash = .23f;
            Emit(f.Hp <= 0 ? "fall" : "hurt", f.Pos, default, damage, f.Id);
        }

        // Use visible waypoints on both sides of a pond. Cache routing for a few ticks.
        static readonly V[] Detours ={new V(355,272),new V(614,278),new V(359,472),new V(613,483),
            new V(1033,471),new V(1290,468),new V(1030,675),new V(1290,656),new V(846,449)};
        static V Route(Enemy e, V goal)
        {
            if (Court.Clear(e.Pos, goal, e.Radius)) return goal;
            float best = float.MaxValue; V result = goal;
            foreach (var w in Detours)
            {
                if ((w - e.Pos).Length < 18 || !Court.Clear(e.Pos, w, e.Radius)) continue;
                float cost = (e.Pos - w).Length + (goal - w).Length + (Court.Clear(w, goal, e.Radius) ? 0 : 670);
                if (cost < best) { result = w; best = cost; }
            }
            return result;
        }
        void Think(Enemy e)
        {
            e.Flash = Down(e.Flash); e.Shock = Down(e.Shock); e.Stun = Down(e.Stun); e.Air = Down(e.Air);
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
            if (e.Stun > 0 || e.Hp <= 0) return;
            e.Cooldown = Down(e.Cooldown); e.Strike = Down(e.Strike);
            if (e.Strike > 0) return;
            if (e.Windup > 0)
            {
                e.Windup = Down(e.Windup);
                if (e.Windup > 0) return;
                e.Strike = .39f; e.Cooldown = e.Boss ? .72f : e.Ranged ? 2.25f : 1.22f;
                Emit(e.Ranged ? "orb" : "stab", e.Pos, e.Aim);
                if (e.Ranged) shots.Add(new Shot { Id = nextId++, Pos = e.Pos, Dir = e.Dir, Damage = e.Damage, Life = 2.2f });
                else
                {
                    foreach (var f in players)
                        if ((Court.Nearest(f.Pos, e.Pos, e.Aim) - f.Pos).Length < (e.Boss ? 48 : 25) && Court.Clear(e.Pos, f.Pos)) Hurt(f, e.Damage);
                    e.Pos = Court.Move(e.Pos, e.Dir * (e.Boss ? 103 : 64), e.Radius, false);
                }
                return;
            }
            Fighter nearest = null; float distance = float.MaxValue;
            foreach (var f in players)
            {
                float d = (f.Pos - e.Pos).Length;
                if (f.Hp > 0 && d < distance) { distance = d; nearest = f; }
            }
            if (nearest == null) return;
            e.Target = nearest.Id;
            var dir = (nearest.Pos - e.Pos).Unit;
            if (dir.Length > .1f) e.Dir = dir;
            bool sight = distance <= e.Range && Court.Clear(e.Pos, nearest.Pos);
            if (sight && e.Cooldown <= 0)
            {
                e.Origin = e.Pos; e.Windup = e.Tell;
                e.Aim = Court.Move(e.Pos, e.Dir * (e.Ranged ? distance : e.Range), 3, false);
                Emit("warn", e.Pos, e.Aim); return;
            }
            e.PathTime = Down(e.PathTime);
            if (!sight || distance > e.Range * .66f)
            {
                if (e.PathTime <= 0) { e.Waypoint = Route(e, nearest.Pos); e.PathTime = .21f; }
                dir = (e.Waypoint - e.Pos).Unit;
            }
            else dir = distance < e.Radius + 19 ? dir * -1 : default;
            foreach (var other in enemies) if (other != e)
            {
                var away = e.Pos - other.Pos;
                if (away.Length < e.Radius + other.Radius + 3) dir += away.Unit * .86f;
            }
            if (dir.Length > .1f) { e.Pos = Court.Move(e.Pos, dir.Unit * (Dt * e.Speed), e.Radius); e.Moving = true; }
        }
        void TickShots()
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i]; s.Life -= Dt; s.Pos += s.Dir * (Dt * 285);
                if (!Court.Open(s.Pos, 4)) s.Life = 0;
                if (s.Life > 0) foreach (var f in players)
                    if (f.Hp > 0 && (f.Pos - s.Pos).Length < 20) { Hurt(f, s.Damage); s.Life = 0; break; }
                if (s.Life <= 0) shots.RemoveAt(i); else shots[i] = s;
            }
        }
    }
}
