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
        void Push(Fighter f, Enemy e, V delta)
        {
            if (e.Hp <= 0) return;
            if (e.Boss) { combat.Effects.Interrupt(e, .4f, true); FighterBuffs.BarrierFor(f, false); return; }
            V start = e.Pos;
            V end = Court.Move(start, delta, e.Radius, false);
            bool wall = (end - start - delta).Length > 2;
            bool collision = wall;
            if (wall) combat.Effects.Shred(e, 2 + .6f * f.Rank(Surge), .32f);
            foreach (var other in enemies)
            {
                if (other == e || other.Hp <= 0 || (Court.Nearest(other.Pos, start, end) - other.Pos).Length > other.Radius + e.Radius) continue;
                collision = true; combat.Effects.Interrupt(other, .5f, true); combat.Damage.Apply(f, other, f.StatValue(Stat.Attack) * .75f); break;
            }
            combat.Effects.Interrupt(e, collision ? .54f : .23f, collision); FighterBuffs.BarrierFor(f, collision);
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
                    { combat.Effects.Interrupt(t, .6f, true); combat.Damage.Apply(z.Owner, t, z.Owner.StatValue(Stat.Attack) * 1.45f); }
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
                            combat.Hits.Resolve(z.Owner, target, z.Owner.MagicDamage() * (2 + .55f * z.Owner.Rank(Starfall)), HitKind.Spell);
                    continue;
                }
                Emit("wake", z.A, z.B);
                foreach (var e in enemies)
                {
                    V foot = Court.Nearest(e.Pos, z.A, z.B);
                    if ((e.Pos - foot).Length > 32 + e.Radius || !Court.Clear(foot, e.Pos)) continue;
                    combat.Damage.Apply(z.Owner, e, z.Owner.StatValue(Stat.Attack) * (.56f + .19f * z.Owner.Rank(Wake)));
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
                        landed = true; FighterBuffs.Gain(f, id == Magic ? 13 : 8);
                        if (f.Rank(Triple) > 0)
                        {
                            f.Combo = f.ComboTarget == e.Id ? f.Combo + 1 : 1; f.ComboTarget = e.Id;
                            if (f.Combo >= 3) { EnemyEffects.ApplyBleed(f, e, f.Rank(Triple)); f.Combo = 0; }
                        }
                    }
                    float before = e.Hp;
                    combat.Hits.Resolve(f, e, f.StatValue(Stat.Attack) * mult, HitKind.Blade);
                    if (basic && e.Hp > 0 && strike.Move == Motion.Slam) combat.Effects.Interrupt(e, .35f, false);
                    if (basic && e.Hp > 0 && id == Spear && strike.Move == Motion.Sweep) combat.Effects.Interrupt(e, .24f, false);
                    if (heavy && id == Spear && e.Hp > 0)
                    {
                        combat.Effects.Shred(e, 3, .25f);
                        Push(f, e, f.Aim * 82);
                    }
                    if (heavy && id == Hammer)
                    {
                        if (winding) combat.Vitals.Drain(f, e, 100);
                        Push(f, e, delta.Unit * 102);
                    }
                    if (heavy && id == Magic) combat.Vitals.Drain(f, e, Math.Min(100, (before - e.Hp) * 1.3f));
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
                Swing(f, id == Magic ? (f.Empowered ? 245 : 152) : 126, (id == Magic ? 1.85f + f.StatValue(Stat.Power) / 55 : 2.15f) * force, id == Hammer, true);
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
            FighterBuffs.Tick(f);
            f.Dash = Down(f.Dash); f.AttackTime = Down(f.AttackTime); f.HitFlash = Down(f.HitFlash);
            combat.Vitals.Tick(f);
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
                float speed = f.StatValue(Stat.Speed) * (f.ChargeSlot >= 0 ? .45f : f.Spin > 0 && f.Slots[0] == Greatsword ? .52f : f.AttackTime > 0 ? .68f : 1);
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
                    float mult = FighterBuffs.OnBasicImpact(f, profile.Damage);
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
                float rate = profile.Period * 100 / f.StatValue(Stat.Haste);
                rate = FighterBuffs.ConsumeAttackPeriod(f, rate);
                rate = profile.Timing.Duration(rate / profile.Period) * Dt;
                f.Cd[3] = f.BasicLength = rate;
                f.SwingAim = f.Aim; f.Winding = true;
                f.AttackTime = rate; f.ChainWindow = rate + .42f;
            }
        }
    }
}
