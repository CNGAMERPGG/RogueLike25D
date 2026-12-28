using System;
using System.Collections.Generic;
using static RogueLike25D.Moonwell.Skill;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        sealed class Zone
        {
            public Fighter Owner;
            public V A, B;
            public float Life;
            public bool Crack;
        }
        readonly List<Zone> zones = new List<Zone>();
        static void Gain(Fighter f, float n) { f.Fury = Math.Min(100, f.Fury + n); }
        static float Atk(Fighter f) => f.Stats[0];
        static float Spell(Fighter f) => f.Stats[5];
        static float MagicDamage(Fighter f) => Atk(f) * .6f + Spell(f) * .85f;
        static void Heal(Fighter f, float n) { if (f.Hp > 0) f.Hp = Math.Min(f.HpMax, f.Hp + n); }
        static void Shred(Enemy e, float secs, float amount)
        {
            e.ArmorTime = Math.Max(e.ArmorTime, secs);
            e.Shred = Math.Max(e.Shred, amount);
        }
        void Damage(Fighter f, Enemy e, float n, bool critical = false)
        {
            if (e.Hp <= 0 || n <= 0) return;
            n *= 1 + e.Shred; e.Hp = Math.Max(0, e.Hp - n); e.Flash = .105f;
            Emit(critical ? "crit" : "hit", e.Pos, f.Pos, n, f.Id);
            if (e.Hp <= 0) { f.Kills++; Gain(f, 8); Emit("break", e.Pos, default, 0, f.Id); }
        }
        static void BleedOn(Fighter f, Enemy e, int rank)
        {
            e.Stacks = Math.Min(3, e.Stacks + 1); e.Bleed = 3;
            e.BleedDamage = Math.Max(e.BleedDamage, Atk(f) * (.087f + .03f * rank)); e.BleedOwner = f.Id;
        }
        void Interrupt(Enemy e, float duration, bool lift)
        {
            if (e.Boss)
            {
                e.Poise += lift ? 34 : 16;
                if (e.Poise >= 100) { e.Poise = 0; Shred(e, 3, .45f); Emit("breakGuard", e.Pos); }
                return;
            }
            e.Windup = e.Strike = 0; e.Cooldown = Math.Max(.45f, e.Cooldown);
            e.Stun = Math.Max(e.Stun, duration); if (lift) e.Air = .42f;
        }
        void Zap(Fighter f, Enemy e)
        {
            if (e.Hp <= 0) return;
            float power = MagicDamage(f) * (.32f + .09f * f.Rank(Lightning) + .075f * f.Rank(Thunder) * (f.Thunder > 0 ? 1 : 0));
            Damage(f, e, power);
            Emit("bolt", f.Pos, e.Pos);
            if (e.Stacks == 0 || e.Shock > 0) return;
            e.Shock = .8f; Interrupt(e, .36f, false);
            Enemy next = null; float best = 148;
            foreach (var target in enemies)
            {
                var dist = (target.Pos - e.Pos).Length;
                if (target != e && target.Hp > 0 && dist < best && Court.Clear(target.Pos, e.Pos)) { best = dist; next = target; }
            }
            if (next != null) { Emit("bolt", e.Pos, next.Pos); Damage(f, next, power * 1.45f); }
        }

        // Derived hits inherit element and crit but never spawn more waves, counters or attack stacks.
        void Hit(Fighter f, Enemy e, float baseDamage, bool blade = false, bool wave = false, bool forceBack = false)
        {
            if (e.Hp <= 0) return;
            bool back = forceBack || (f.Pos - e.Pos).Unit.Dot(e.Dir) < -.38f;
            if (f.Hunt > 0 && e.Stacks == 0) BleedOn(f, e, 0);
            bool crit = (e.Stacks > 0 && f.Hunt > 0) || Roll(100) < f.Stats[7];
            Damage(f, e, baseDamage * (crit ? f.Stats[8] / 100 : 1), crit);
            if (!blade && !wave || e.Hp <= 0) return;
            if (f.Rank(Bleed) > 0) BleedOn(f, e, f.Rank(Bleed));
            bool electric = f.Rank(Lightning) > 0 || f.Slots[0] == Magic;
            if (electric || f.Thunder > 0) Zap(f, e);
            if (!blade) return;
            if (electric && f.Thunder > 0)
                foreach (var t in enemies)
                    if (t != e && t.Hp > 0 && (t.Pos - e.Pos).Length < 110 && Court.Clear(t.Pos, e.Pos))
                    { Damage(f, t, MagicDamage(f) * .37f); Emit("bolt", e.Pos, t.Pos); }
            if (f.ReadyStrike)
            {
                f.ReadyStrike = false; Damage(f, e, Atk(f) * (.55f + .2f * f.Rank(Riposte)));
                Emit("cut", e.Pos + e.Dir * (-35), e.Pos); back = true;
            }
            if (f.Rank(Back) > 0)
            {
                if (back) e.WeakOwner = f.Id;
                else if (e.WeakOwner == f.Id) { e.WeakOwner = 0; Damage(f, e, Atk(f) * (.75f + .25f * f.Rank(Back))); }
            }
            if (f.Rank(Edge) > 0)
            {
                if ((e.Pos - f.Pos).Length > 62) Shred(e, 2, .06f + .04f * f.Rank(Edge));
                else Gain(f, 3);
            }
        }

        void BarrierFor(Fighter f, bool collision)
        {
            if (f.Rank(Barrier) == 0) return;
            f.Shield = Math.Max(f.Shield, (9 + 5 * f.Rank(Barrier)) * (collision ? 2 : 1)); f.ShieldTime = 3.5f;
        }
        void Push(Fighter f, Enemy e, V delta)
        {
            if (e.Hp <= 0) return;
            if (e.Boss) { Interrupt(e, .4f, true); BarrierFor(f, false); return; }
            V start = e.Pos;
            e.Pos = Court.Move(start, delta, e.Radius, false);
            bool wall = (e.Pos - start - delta).Length > 2;
            bool collision = wall;
            if (wall) Shred(e, 2 + .6f * f.Rank(Surge), .32f);
            foreach (var other in enemies)
            {
                if (other == e || other.Hp <= 0 || (Court.Nearest(other.Pos, start, e.Pos) - other.Pos).Length > other.Radius + e.Radius) continue;
                collision = true; Interrupt(other, .5f, true); Damage(f, other, Atk(f) * .75f); break;
            }
            Interrupt(e, collision ? .54f : .23f, collision); BarrierFor(f, collision);
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i];
                if (z.Crack && (z.A - Court.Nearest(z.A, start, e.Pos)).Length < 106)
                {
                    zones.RemoveAt(i); Emit("quake", z.A, default, 134);
                    foreach (var t in enemies) if (t.Hp > 0 && (t.Pos - z.A).Length < 134 && Court.Clear(t.Pos, z.A))
                    { Interrupt(t, .6f, true); Damage(z.Owner, t, Atk(z.Owner) * 1.45f); }
                }
            }
        }
        void DashTo(Fighter f, V delta)
        {
            V old = f.Pos;
            f.Pos = Court.Move(old, delta, 12, false);
            Emit("dash", old, f.Pos);
            if (f.Rank(Wake) > 0) zones.Add(new Zone { Owner = f, A = old, B = f.Pos, Life = .29f });
        }
        void TickZones()
        {
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i]; z.Life -= Dt;
                if (z.Life > 0) continue;
                zones.RemoveAt(i); if (z.Crack) continue;
                Emit("wake", z.A, z.B);
                foreach (var e in enemies)
                {
                    V foot = Court.Nearest(e.Pos, z.A, z.B);
                    if ((e.Pos - foot).Length > 32 + e.Radius || !Court.Clear(foot, e.Pos)) continue;
                    Damage(z.Owner, e, Atk(z.Owner) * (.56f + .19f * z.Owner.Rank(Wake)));
                }
            }
        }
        static bool InCone(Fighter f, Enemy e, float radius, float cosine)
        {
            var delta = e.Pos - f.Pos;
            return e.Hp > 0 && delta.Length <= radius + e.Radius && (delta.Length <= e.Radius || delta.Unit.Dot(f.Aim) >= cosine) && Court.Clear(f.Pos, e.Pos);
        }
        void Swing(Fighter f, float radius, float mult, bool circle = false, bool heavy = false)
        {
            var id = f.Slots[0];
            bool wave = f.Waves > 0, landed = false;
            if (wave)
            {
                for (int j = 0; j < (circle ? 4 : 1); j++)
                {
                    var dir = j == 0 ? f.Aim : j == 1 ? new V(-f.Aim.Y, f.Aim.X) : j == 2 ? f.Aim * -1 : new V(f.Aim.Y, -f.Aim.X);
                    Emit("wave", f.Pos, Court.Move(f.Pos, dir * 243, 3, false));
                }
            }
            foreach (var e in enemies)
            {
                var delta = e.Pos - f.Pos;
                bool close = InCone(f, e, radius, circle ? -1.01f : id == Twins ? .32f : .02f);
                float dot = delta.Unit.Dot(f.Aim);
                bool ranged = wave && delta.Length < 243 + e.Radius && (circle ? Math.Abs(dot) > .90f || Math.Abs(dot) < .43f : dot > .90f) && Court.Clear(f.Pos, e.Pos);
                if (!close && !ranged) continue;
                if (close)
                {
                    bool winding = e.Windup > 0;
                    if (!landed)
                    {
                        landed = true; Gain(f, id == Magic ? 13 : 8);
                        if (f.Rank(Triple) > 0)
                        {
                            f.Combo = f.ComboTarget == e.Id ? f.Combo + 1 : 1; f.ComboTarget = e.Id;
                            if (f.Combo >= 3) { BleedOn(f, e, f.Rank(Triple)); f.Combo = 0; }
                        }
                    }
                    Hit(f, e, Atk(f) * mult, true);
                    if (heavy && id == Hammer)
                    {
                        if (winding) Heal(f, f.HpMax * .07f);
                        Push(f, e, delta.Unit * 102);
                    }
                    if (heavy && id == Magic) Heal(f, Math.Min(f.HpMax * .09f, MagicDamage(f) * .48f));
                }
                if (ranged) Hit(f, e, Atk(f) * (.42f + .135f * f.Rank(Waves)) + Spell(f) * .38f, false, true);
            }
        }
        void WeaponArt(Fighter f)
        {
            var id = f.Slots[0]; f.Cd[0] = Blades.Cooldown[(int)id];
            f.Empowered = f.Fury >= 100;
            float force = f.Empowered ? 1.5f : 1;
            if (id == Hammer) force *= .86f + .004f * f.Fury;
            if (f.Empowered) f.Fury = 10 * f.Rank(Resolve);
            else if (id == Hammer) f.Fury = 0;
            if (id == Greatsword || id == Twins)
            {
                f.Spin = id == Twins ? 3 : 2; f.SpinTime = 0; Emit("spin", f.Pos, default, 0, f.Id);
            }
            else
            {
                f.AttackTime = .31f;
                if (id == Magic) { DashTo(f, f.Aim * 68); Emit("bolt", f.Pos, f.Pos + f.Aim * 172); }
                else Emit("quake", f.Pos, default, 126);
                Swing(f, id == Magic ? (f.Empowered ? 245 : 152) : 126, (id == Magic ? 1.85f + Spell(f) / 55 : 2.15f) * force, id == Hammer, true);
            }
        }
        void Control(Fighter f, Command cmd, Press edge)
        {
            for (int i = 0; i < f.Cd.Length; i++) f.Cd[i] = Down(f.Cd[i]);
            f.Dash = Down(f.Dash); f.AttackTime = Down(f.AttackTime); f.HitFlash = Down(f.HitFlash);
            f.Hunt = Down(f.Hunt); f.Waves = Down(f.Waves); f.Thunder = Down(f.Thunder);
            f.Counter = Down(f.Counter); f.Return = Down(f.Return); f.ShieldTime = Down(f.ShieldTime);
            if (f.ShieldTime <= 0) f.Shield = 0;
            if (f.Guard > 0 && (f.Guard = Down(f.Guard)) <= 0) { Swing(f, 83, 1); f.AttackTime = .25f; }
            if (f.Scale > 0 && (f.Scale = Down(f.Scale)) <= 0) ReleaseScale(f);
            if (f.Debt > 0)
            {
                float loss = Math.Min(f.Debt, f.Debt * Dt / Math.Max(Dt, f.DebtTime)); f.Debt -= loss; f.DebtTime = Down(f.DebtTime);
                f.Hp = Math.Max(0, f.Hp - loss); if (f.Hp <= 0) { Emit("fall", f.Pos); return; }
            }
            Heal(f, f.Stats[4] * Dt);
            if (cmd.Aim.Length > .001f) f.Aim = cmd.Aim.Unit;
            var move = cmd.Move.Unit;
            f.Moving = move.Length > .01f;
            if (f.Moving)
            {
                float speed = f.Stats[6] * (f.ChargeSlot >= 0 ? .45f : f.Spin > 0 && f.Slots[0] == Greatsword ? .52f : 1);
                V old = f.Pos; f.Pos = Court.Move(old, move * (speed * Dt)); f.Stride += (f.Pos - old).Length;
            }
            f.Facing = f.Moving && f.AttackTime <= 0 ? move : f.Aim;
            if ((edge & Press.Dodge) != 0 && f.Cd[4] <= 0)
            {
                f.Cd[4] = 1.5f; f.Dash = .29f; DashTo(f, (f.Moving ? move : f.Aim) * 104);
            }
            if (f.ChargeSlot >= 0)
            {
                f.Charge += Dt;
                if ((cmd.Buttons & (f.ChargeSlot == 1 ? Press.E : Press.R)) == 0 || f.Charge >= 1.5f) ReleaseDraw(f);
                return;
            }
            if ((edge & Press.E) != 0) Cast(f, 1);
            if ((edge & Press.R) != 0 && f.ChargeSlot < 0) Cast(f, 2);
            if (f.ChargeSlot >= 0) return;
            if ((edge & Press.Weapon) != 0 && f.Cd[0] <= 0 && f.Spin == 0) WeaponArt(f);
            if (f.Spin == 0) f.SpinTime = Down(f.SpinTime);
            if (f.Spin > 0)
            {
                f.SpinTime -= Dt;
                if (f.SpinTime <= 0)
                {
                    bool twin = f.Slots[0] == Twins;
                    Swing(f, twin ? 114 : 129, (twin ? .9f : 1.42f) * (f.Empowered ? 1.5f : 1), true);
                    f.Spin--; f.SpinTime = twin ? .33f : .49f; f.AttackTime = f.SpinTime;
                }
                return;
            }
            if ((cmd.Buttons & Press.Attack) != 0 && f.SpinTime <= 0 && f.Cd[3] <= 0 && f.Guard <= 0)
            {
                bool twin = f.Slots[0] == Twins, hammer = f.Slots[0] == Hammer;
                float rate = (twin ? .29f : hammer ? .67f : .48f) * 100 / f.Stats[1];
                if (f.Rank(Triple) > 0 && f.Fast > 0) { rate *= .65f; f.Fast--; }
                f.Cd[3] = rate; f.AttackTime = Math.Min(.34f, rate);
                Emit("slash", f.Pos, f.Pos + f.Aim * 90, 0, f.Id);
                Swing(f, twin ? 76 : hammer ? 95 : 103, twin ? .74f : hammer ? 1.52f : 1.1f);
            }
        }
    }
}
