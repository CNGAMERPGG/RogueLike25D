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
            public bool Crack, Star;
        }
        readonly List<Zone> zones = new List<Zone>();
        static void Gain(Fighter f, float n) { f.Fury = Math.Min(100, f.Fury + n); }
        static float Atk(Fighter f) => f.Stats[0];
        static float Spell(Fighter f) => f.Stats[5];
        static float MagicDamage(Fighter f) => Atk(f) * .6f + Spell(f) * .85f;
        void Shred(Enemy e, float secs, float amount)
        {
            if (amount > e.Shred) Emit("shred", e.Pos);
            e.ArmorTime = Math.Max(e.ArmorTime, secs);
            e.Shred = Math.Max(e.Shred, amount);
        }
        void Damage(Fighter f, Enemy e, float n, bool critical = false)
        {
            if (e.Hp <= 0 || n <= 0) return;
            if (e.Hp < e.HpMax * .35f) n *= 1 + .15f * f.Stack(Blessing.Mercy);
            if (e.Stun > 0 || e.Shred > 0 || e.Vulnerable > 0) n *= 1 + .18f * f.Stack(Blessing.Breaker);
            if (f.FocusTime > 0) n *= 1 + .1f * f.Stack(Blessing.Focus);
            n *= 1 + e.Shred + (e.Vulnerable > 0 ? .35f : 0); e.Hp = Math.Max(0, e.Hp - n); e.Alert = true; e.Flash = .105f;
            Emit(critical ? "crit" : "hit", e.Pos, f.Pos, n, f.Id);
            if (e.Hp <= 0 && e.Frozen > 0) Emit(Cue.Thaw, e.Pos);
            if (e.Hp <= 0) { f.Kills++; f.Cd[0] = Math.Max(0, f.Cd[0] - .35f * f.Stack(Blessing.Tide)); Gain(f, 8); Emit("break", e.Pos, default, 0, f.Id); }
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
                Emit("resist", e.Pos);
                e.Poise += lift ? 34 : 16;
                if (e.Poise >= 100) { e.Poise = 0; Shred(e, 3, .45f); Emit("breakGuard", e.Pos); }
                return;
            }
            e.Block = e.Feint = 0; e.FollowUp = e.Retaliate = false; e.Decide = 0;
            e.Windup = e.Strike = 0; e.Travel = 0; e.Marks = Array.Empty<V>(); e.Cooldown = Math.Max(.45f, e.Cooldown);
            e.Stun = Math.Max(e.Stun, duration); if (lift) e.Air = .42f;
        }
        void Zap(Fighter f, Enemy e)
        {
            if (e.Hp <= 0) return;
            float power = MagicDamage(f) * (.32f + .09f * f.Rank(Lightning) + .075f * f.Rank(Thunder) * (f.Thunder > 0 ? 1 : 0));
            Damage(f, e, power);
            Emit("bolt", f.Pos, e.Pos, (int)BoltStyle.Strike, f.Id);
            if (e.Stacks == 0 || e.Shock > 0) return;
            e.Shock = .8f; Interrupt(e, .36f, false);
            if (!e.Boss) e.Paralyzed = .36f;
            Emit("conduct", e.Pos);
            Enemy next = null; float best = 148;
            foreach (var target in enemies)
            {
                var dist = (target.Pos - e.Pos).Length;
                if (target != e && target.Hp > 0 && dist < best && Court.Clear(target.Pos, e.Pos)) { best = dist; next = target; }
            }
            if (next != null) { Emit("bolt", e.Pos, next.Pos, (int)BoltStyle.Conduct, f.Id); Damage(f, next, power * 1.45f); }
        }

        // Derived hits inherit element and crit but never spawn more waves, counters or attack stacks.
        void Hit(Fighter f, Enemy e, float baseDamage, bool blade = false, bool wave = false, bool forceBack = false)
        {
            if (e.Hp <= 0) return;
            bool back = forceBack || (f.Pos - e.Pos).Unit.Dot(e.Dir) < -.38f;
            if (e.Block > 0 && !back && (blade || wave))
            {
                e.Retaliate = true; e.Block = 0; e.Cooldown = .06f; e.Decide = 0;
                Emit("block", e.Pos); return;
            }
            if (f.Hunt > 0 && e.Stacks == 0) BleedOn(f, e, 0);
            if (e.Stacks > 0 && f.Hunt > 0) Emit("hunt", e.Pos);
            bool crit = (e.Stacks > 0 && f.Hunt > 0) || Roll(100) < f.Stats[7];
            if (blade && e.Hp > .75f * e.HpMax) baseDamage *= 1 + .18f * f.Rank(Ambush);
            Damage(f, e, baseDamage * (crit ? f.Stats[8] / 100 : 1), crit);
            if (blade && f.Rank(Siphon) > 0 && ++f.LeechHits % 4 == 0)
                Drain(f, e, 12 + 8 * f.Rank(Siphon));
            if (blade && f.Rank(Reverb) > 0)
                foreach (var other in enemies)
                    if (other != e && other.Hp > 0 && (other.Pos - e.Pos).Length <= 78 && Court.Clear(e.Pos, other.Pos))
                    {
                        Damage(f, other, baseDamage * (.09f + .06f * f.Rank(Reverb)));
                        Emit("echoHit", e.Pos, other.Pos);
                    }
            if (!blade && !wave || e.Hp <= 0) return;
            // Brief recoil between attacks. Only a committed finishing blow cancels a windup.
            if (blade && !e.Boss && e.Travel <= 0 && e.FlinchLock <= 0 && e.Strike <= 0)
            {
                bool finisher = f.Spin > 0 || forceBack || f.ChargeSlot >= 0;
                if (e.Windup <= 0 || finisher)
                {
                    e.FlinchLock = .86f;
                    Interrupt(e, finisher ? .18f : .105f, false);
                }
            }
            if (f.Rank(Bleed) > 0) BleedOn(f, e, f.Rank(Bleed));
            bool electric = f.Rank(Lightning) > 0 || f.Slots[0] == Magic;
            if (electric || f.Thunder > 0) Zap(f, e);
            if (!blade) return;
            if (electric && f.Thunder > 0)
                foreach (var t in enemies)
                    if (t != e && t.Hp > 0 && (t.Pos - e.Pos).Length < 110 && Court.Clear(t.Pos, e.Pos))
                    { Damage(f, t, MagicDamage(f) * .37f); Emit("bolt", e.Pos, t.Pos, (int)BoltStyle.Fork, f.Id); }
            if (f.ReadyStrike)
            {
                f.ReadyStrike = false; Damage(f, e, Atk(f) * (.55f + .2f * f.Rank(Riposte)));
                Emit("riposte", e.Pos + e.Dir * (-35), e.Pos); back = true;
            }
            if (f.Rank(Back) > 0)
            {
                if (back) e.WeakOwner = f.Id;
                else if (e.WeakOwner == f.Id) { e.WeakOwner = 0; Emit("weakHit", e.Pos); Damage(f, e, Atk(f) * (.75f + .25f * f.Rank(Back))); }
            }
            if (f.Rank(Edge) > 0)
            {
                if ((e.Pos - f.Pos).Length > .78f * WeaponProfile.Of(f.Slots[0]).Reach) Shred(e, 2, .06f + .04f * f.Rank(Edge));
                else Gain(f, 3);
            }
        }

        void Drain(Fighter f, Enemy e, float points)
        {
            if (points > 0 && f.Hp > 0 && f.Hp < f.HpMax) Emit("drain", e.Pos, f.Pos, 0, f.Id);
            ChargeHeal(f, ref f.DrainCharge, points);
        }
        void BarrierFor(Fighter f, bool collision)
        {
            if (f.Rank(Barrier) == 0) return;
            f.Shield = Math.Max(f.Shield, .5f * ((f.Rank(Barrier) + 1) / 2) * (collision ? 2 : 1)); f.ShieldTime = 3 + .5f * f.Rank(Barrier);
        }
        void Push(Fighter f, Enemy e, V delta)
        {
            if (e.Hp <= 0) return;
            if (e.Boss) { Interrupt(e, .4f, true); BarrierFor(f, false); return; }
            V start = e.Pos;
            V end = Court.Move(start, delta, e.Radius, false);
            bool wall = (end - start - delta).Length > 2;
            bool collision = wall;
            if (wall) Shred(e, 2 + .6f * f.Rank(Surge), .32f);
            foreach (var other in enemies)
            {
                if (other == e || other.Hp <= 0 || (Court.Nearest(other.Pos, start, end) - other.Pos).Length > other.Radius + e.Radius) continue;
                collision = true; Interrupt(other, .5f, true); Damage(f, other, Atk(f) * .75f); break;
            }
            Interrupt(e, collision ? .54f : .23f, collision); BarrierFor(f, collision);
            Travel(e, end, .18f, true);
            Emit("push", start, end);
            if (wall) Emit("wall", end);
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i];
                if (z.Crack && (z.A - Court.Nearest(z.A, start, end)).Length < 106)
                {
                    zones.RemoveAt(i); Emit("rupture", z.A, default, 134);
                    foreach (var t in enemies) if (t.Hp > 0 && (t.Pos - z.A).Length < 134 && Court.Clear(t.Pos, z.A))
                    { Interrupt(t, .6f, true); Damage(z.Owner, t, Atk(z.Owner) * 1.45f); }
                }
            }
        }
        void DashTo(Fighter f, V delta)
        {
            V old = f.Pos;
            f.Pos = Court.Move(old, delta, 12, false);
            f.ContactGrace = Math.Max(f.ContactGrace, .24f); f.Recoil = default;
            Emit("dash", old, f.Pos, 0, f.Id);
            if (f.Rank(Wake) > 0)
            {
                Emit("ripple", old, f.Pos);
                zones.Add(new Zone { Owner = f, A = old, B = f.Pos, Life = .29f });
            }
        }
        void TickZones()
        {
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i]; z.Life -= Dt;
                if (z.Life > 0) continue;
                zones.RemoveAt(i); if (z.Crack) continue;
                if (z.Star)
                {
                    Emit("quake", z.A, default, 98);
                    foreach (var target in enemies)
                        if (target.Hp > 0 && (target.Pos - z.A).Length <= 98 + target.Radius && Court.Clear(z.A, target.Pos))
                            Hit(z.Owner, target, MagicDamage(z.Owner) * (2 + .55f * z.Owner.Rank(Starfall)));
                    continue;
                }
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
        void Swing(Fighter f, float radius, float mult, bool circle = false, bool heavy = false, bool basic = false)
        {
            var id = f.Slots[0];
            bool wave = f.Waves > 0, landed = false;
            var strike = WeaponProfile.Of(id, basic ? f.ChainStep : 0);
            if (wave) LaunchWave(f, circle);
            foreach (var e in enemies)
            {
                var delta = e.Pos - f.Pos;
                bool close;
                if ((basic && strike.Move == Motion.Thrust) || (id == Spear && heavy))
                {
                    float along = delta.Dot(f.Aim);
                    float across = Math.Abs(delta.X * f.Aim.Y - delta.Y * f.Aim.X);
                    close = e.Hp > 0 && along >= -e.Radius && along <= radius + e.Radius &&
                        across <= (heavy ? 22 : 9) + e.Radius && Court.Clear(f.Pos, e.Pos);
                }
                else if (basic && strike.Move == Motion.Slam)
                    close = e.Hp > 0 && (delta - f.Aim * (radius * .59f)).Length <= radius * .41f + e.Radius && Court.Clear(f.Pos, e.Pos);
                else close = InCone(f, e, radius, basic ? (float)Math.Cos(strike.HalfAngle) :
                    circle ? -1.01f : id == Twins ? .32f : .02f);
                if (close)
                {
                    bool winding = e.Windup > 0;
                    if (!landed)
                    {
                        if (basic && (id == Greatsword || id == Hammer))
                            Emit("weight", f.Pos, f.Pos + f.Aim, (int)id, f.Id, f.ChainStep);
                        landed = true; Gain(f, id == Magic ? 13 : 8);
                        if (f.Rank(Triple) > 0)
                        {
                            f.Combo = f.ComboTarget == e.Id ? f.Combo + 1 : 1; f.ComboTarget = e.Id;
                            if (f.Combo >= 3) { BleedOn(f, e, f.Rank(Triple)); f.Combo = 0; }
                        }
                    }
                    float before = e.Hp;
                    Hit(f, e, Atk(f) * mult, true);
                    if (basic && e.Hp > 0 && strike.Move == Motion.Slam) Interrupt(e, .35f, false);
                    if (basic && e.Hp > 0 && id == Spear && strike.Move == Motion.Sweep) Interrupt(e, .24f, false);
                    if (heavy && id == Spear && e.Hp > 0)
                    {
                        Shred(e, 3, .25f);
                        Push(f, e, f.Aim * 82);
                    }
                    if (heavy && id == Hammer)
                    {
                        if (winding) Drain(f, e, 100);
                        Push(f, e, delta.Unit * 102);
                    }
                    if (heavy && id == Magic) Drain(f, e, Math.Min(100, (before - e.Hp) * 1.3f));
                }

            }
        }
        static void CancelBasic(Fighter f)
        {
            if (!f.InBasic) return;
            f.BasicLength = f.Cd[3] = f.ChainWindow = f.AttackTime = 0;
            f.Winding = false;
            f.Buffered = 0;
        }

        void WeaponArt(Fighter f)
        {
            CancelBasic(f);
            var id = f.Slots[0]; f.Cd[0] = SkillCatalog.Get(id).Cooldown;
            f.Empowered = f.Fury >= 100;
            float force = f.Empowered ? 1.5f : 1;
            if (id == Hammer) force *= .86f + .004f * f.Fury;
            if (f.Empowered) f.Fury = 10 * f.Rank(Resolve);
            else if (id == Hammer) f.Fury = 0;
            f.ArtTime = id == Spear ? .35f : .31f;
            f.SwingAim = f.Aim;
            if (id == Spear)
            {
                float reach = f.Empowered ? 216 : 165;
                f.AttackTime = f.ArtTime;
                Emit("pierce", f.Pos, f.Pos + f.Aim * reach, reach, f.Id);
                Swing(f, reach, 1.95f * force, false, true);
            }
            else if (id == Greatsword || id == Twins)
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
            // Refill one charge at a time. Spending the reserve keeps the current timer.
            if (f.Cd[3] < .00001f) f.Cd[3] = 0;
            if (f.Dodges < Fighter.MaxDodges && f.Cd[4] <= .00001f)
            {
                f.Dodges++;
                f.Cd[4] = f.Dodges < Fighter.MaxDodges ? f.DodgeInterval : 0;
            }
            f.ArtTime = Down(f.ArtTime);
            f.RallyTime = Down(f.RallyTime);
            f.FocusTime = Down(f.FocusTime); f.Dash = Down(f.Dash); f.AttackTime = Down(f.AttackTime); f.HitFlash = Down(f.HitFlash);
            f.Hunt = Down(f.Hunt); f.Waves = Down(f.Waves); f.Thunder = Down(f.Thunder);
            f.Counter = Down(f.Counter); f.Return = Down(f.Return); f.ShieldTime = Down(f.ShieldTime);
            if (f.ShieldTime <= 0) f.Shield = 0;
            TickHearts(f);
            if (f.Hp <= 0) return;
            f.ChainWindow = Down(f.ChainWindow);
            f.Stagger = Down(f.Stagger);
            if (f.Stagger > 0 && !f.InBasic) { f.Buffered = 0; return; }
            if (f.Guard > 0 && (f.Guard = Down(f.Guard)) <= 0) { Swing(f, 83, 1); f.AttackTime = .25f; }
            if (f.Scale > 0 && (f.Scale = Down(f.Scale)) <= 0) ReleaseScale(f);
            if (f.HookDelay > 0 && (f.HookDelay = Down(f.HookDelay)) == 0)
            {
                Swing(f, 96, 1 + .28f * f.Rank(Hook), true);
                Emit("quake", f.Pos, default, 96);
            }
            if (cmd.Aim.Length > .001f) f.Aim = cmd.Aim.Unit;
            var move = f.Stagger > 0 ? default : cmd.Move.Unit;
            f.Moving = move.Length > .01f;
            if (f.Moving)
            {
                float speed = f.Stats[6] * (f.ChargeSlot >= 0 ? .45f : f.Spin > 0 && f.Slots[0] == Greatsword ? .52f : f.AttackTime > 0 ? .68f : 1);
                V old = f.Pos; f.Pos = Court.Move(old, move * (speed * Dt)); f.Stride += (f.Pos - old).Length;
            }
            f.Facing = f.Moving && f.AttackTime <= 0 ? move : f.Aim;
            if ((edge & Press.Dodge) != 0 && f.CanDodge)
            {
                bool cancel = f.InBasic;
                f.BasicLength = f.ArtTime = f.Cd[3] = f.ChainWindow = 0; f.Winding = false; f.Buffered = 0;
                if (cancel) { f.AttackTime = f.Stagger = 0; f.Recoil = default; }
                if (f.Dodges == Fighter.MaxDodges) f.Cd[4] = f.DodgeInterval;
                f.Dodges--;
                f.Dash = .29f;
                DashTo(f, (move.Length > 0 ? move : f.Aim) * 104);
                if (cancel) return;
            }
            // Resolve valid casts before impact, including on the contact tick itself.
            bool wasBasic = f.InBasic;
            if (f.ChargeSlot >= 0)
            {
                f.Charge += Dt;
                if ((cmd.Buttons & (f.ChargeSlot == 1 ? Press.E : Press.R)) == 0 || f.Charge >= 1.5f) ReleaseDraw(f);
                return;
            }
            if (f.Stagger <= 0 && (edge & (Press.E | Press.R | Press.Weapon)) != 0)
            {
                if (f.Spin == 0 && f.SpinTime <= 0 && f.ArtTime <= 0)
                {
                    if ((edge & Press.E) != 0) Cast(f, 1);
                    if ((edge & Press.R) != 0 && f.ChargeSlot < 0) Cast(f, 2);
                    if (f.ChargeSlot >= 0) { f.ChainWindow = 0; return; }
                    if ((edge & Press.Weapon) != 0 && f.Slots[0] != None && f.Cd[0] <= 0) WeaponArt(f);
                    if (!f.InBasic && (f.ArtTime > 0 || f.AttackTime > 0)) f.ChainWindow = 0;
                }
            }
            if (f.InBasic)
            {
                if (f.Cd[3] <= .12f && (edge & Press.Attack) != 0) f.Buffered = Press.Attack;
                f.Facing = f.SwingAim;
                var profile = WeaponProfile.Of(f.Slots[0], f.ChainStep);
                if (f.Winding && f.ElapsedTicks >= profile.Timing.Impact(f.AttackTicks))
                {
                    f.Winding = false;
                    V aim = f.Aim;
                    f.Aim = f.SwingAim;
                    float mult = profile.Damage;
                    f.Rhythm = (f.Rhythm + 1) % 3;
                    if (f.Rhythm == 0) mult *= 1 + .25f * f.Stack(Blessing.Tempo);
                    if (f.ReprisalReady) { mult *= 1 + .45f * f.Stack(Blessing.Reprisal); f.ReprisalReady = false; }
                    Emit("slash", f.Pos, f.Pos + f.Aim * profile.Reach, (int)f.Slots[0], f.Id, f.ChainStep);
                    Swing(f, profile.Reach, mult, basic: true);
                    f.Aim = aim;
                }
                return;
            }
            edge |= f.Buffered;
            f.Buffered = 0;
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
            // Holding attack must not restart a cancelled swing on the cast tick.
            if (wasBasic) return;
            if (((cmd.Buttons | edge) & Press.Attack) != 0 && f.SpinTime <= 0 && f.Guard <= 0 && f.ArtTime <= 0 && f.AttackTime < .00001f && f.ChargeSlot < 0 && f.HookDelay <= 0)
            {
                f.ChainStep = f.ChainWindow > 0 ? (f.ChainStep + 1) % WeaponProfile.Count(f.Slots[0]) : 0;
                var profile = WeaponProfile.Of(f.Slots[0], f.ChainStep);
                float rate = profile.Period * 100 / f.Stats[1];
                if (f.RallyTime > 0) rate /= 1.2f + .07f * f.Rank(Rally);
                if (f.Rank(Triple) > 0 && f.Fast > 0) { rate *= .65f; f.Fast--; }
                rate = profile.Timing.Duration(rate / profile.Period) * Dt;
                f.Cd[3] = f.BasicLength = rate;
                f.SwingAim = f.Aim; f.Winding = true;
                f.AttackTime = rate; f.ChainWindow = rate + .42f;
            }
        }
    }
}
