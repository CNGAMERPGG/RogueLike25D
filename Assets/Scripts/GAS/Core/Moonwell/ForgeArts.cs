using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        sealed partial class ForgeFighter
        {
            int recast, bloodRush, lamp, drum, recordStart, bounty, refresh, wallEnd, lureEnd, swapEnd;
            float walk;
            V spot, wall, lure;
            bool WovenCharge => charged && pendingArt != null && pendingArt.Plan[pendingArt.Root].Move == WeaveMove.Charge;
            bool CounterChain => WeavePlan.OnCounter(b.WeaveArt?.Cards, b.WeaveArt?.Cursor ?? 0);
            int ArtPrice(bool automatic) => b.ArtOpeningCost(automatic);
            bool Ready(bool automatic)
            {
                if (f.Cd[1] > 0 || recast != 0) return false;
                if (b.Loom == null) return f.Fury >= ArtPrice(automatic) || R(17) && f.Hp > .5f;
                var state = b.WeaveArt;
                return (state == null || b.Loom.CanFire(state.Cards, 1, state.Cursor, 0)) &&
                    CanPay(ArtPrice(automatic), automatic, b.BloodArt, true);
            }
            void CastArt(bool automatic)
            {
                float beforeCost = f.Fury;
                Cancel(); autoAction = automatic;
                V p = P, dir = Aim, z = Court.Move(p, dir * 165, 5, false);
                if (R(13) && f.Fury >= 100) nextDepth += 16;
                int cost = ArtPrice(automatic);
                if (b.Loom != null) cost = Pay(cost, b.BloodArt);
                else if (f.Fury >= cost) f.Fury -= cost;
                else if (R(17) && f.Hp > .5f) f.Hp -= .5f;
                else return;
                // Reserve no fury for a conditional counter until the guard actually succeeds.
                int counterCost = b.Loom == null && CounterChain ? b.GetArtCost(b.WeaveArt.Cards, b.WeaveArt.Cursor, automatic) : 0;
                if (!automatic) b.UsedManualArt = true;
                var cast = b.WeaveArt == null ? null : Advance(b.WeaveArt, automatic);
                if (cast != null) { cast.CounterCost = counterCost; cast.Paid = cost; }
                bool native = cast == null || cast.Plan[cast.Root].Move == WeaveMove.Native;
                f.Cd[1] = b.ArtPeriod;
                f.ArtTime = .18f; f.SwingAim = dir; f.FocusTime = 3;
                Show("skill", p, z);
                bool original = native || b.BasicGuard && cast.Plan[cast.Root].Move == WeaveMove.Parry;
                RightTraits(automatic, original, p, dir, beforeCost >= cost ? cost : 0);
                if (W == 41 && stock > 0) { Ray(p, z, 46, Atk * .55f * stock); stock = 0; }
                if (R(1)) instant = T + 120;
                if (R(3)) Blast(p, 95, 0, e => Fx.Shred(e, 3, .3f));
                if (R(4)) Wave(p, dir, Atk * .65f);
                if (R(5)) Delay(p, 36, 90, Atk);
                if (R(7)) Blast(p, 80, 0, e => Push(e, (e.Pos - p).Unit * 48));
                if (R(8) && f.Hp <= 2) Shield();
                if (R(9)) Decoy(p, 2);
                if (R(10)) Delay(Closest(p)?.Pos ?? z, 36, 51, Atk);
                if (R(11)) Blast(p, 95, 0, Cold);
                if (R(12)) Pool(p, 3, true);
                if (R(14)) rapid = T + 120;
                if (R(15)) Gain(ClearShots(p, p, 112) * 3);
                if (R(16)) bonusHit = 65;
                if (R(18)) { Ray(p, z + Side(dir) * 66, 14, Atk * .6f); Ray(p, z - Side(dir) * 66, 14, Atk * .6f); }
                if (R(19)) Ray(p, z, 32, Atk * .75f);
                if (R(20)) bloodCrit = true;
                if (R(22) && f.Fury >= 10) { f.Fury -= 10; nextCrit = true; }
                if (R(24)) Move(dir * 48);
                if (R(25) && landing.Length > 0) Blast(landing, 84, 1.1f * Atk);
                if (R(26) && CountNear(100) >= 3) Gain(20);
                if (R(27) && T >= refresh) { Refund(); refresh = T + 480; }
                if (R(28)) Delay(p + dir * 68, 36, 78, 1.4f * Atk);
                if (R(29)) { bounty = T + 180; recordStart = f.Kills; }
                if (R(30)) { var target = Closest(p); if (target != null) Bolt(target); }
                if (R(31)) { Delay(p - dir * 36, 15, 52, Atk * .65f); Delay(p - dir * 78, 32, 52, Atk * .65f); }
                if (!native && cast.Plan[cast.Root].Move == WeaveMove.Charge)
                {
                    // The press commits the cost, cursor and recovery. Only the release
                    // can hit, and only the original held input can earn the charged link.
                    pendingArt = cast;
                    charged = true;
                    chargeStart = T;
                    f.ChargeSlot = 1;
                    f.Charge = 1f / WeavePlan.ChargeTicks;
                    return;
                }
                if (!native)
                {
                    EmitSegment(cast, cast.Root, P, dir);
                    return;
                }
                pendingArt = cast;
                if (cast != null) NativeCue(cast);
                float n = ArtPower;
                switch (A)
                {
                    case 0: spinLeft = 4; f.SpinTime = 1; Spin(); break;
                    case 1: case 14: case 23: charged = true; chargeStart = T; f.ChargeSlot = 1; f.Charge = 0; break;
                    case 2: case 7:
                        pendingGuard = cast; pendingArt = null;
                        Guard(GuardSource.NativeArt, A == 2 ? .6f : .5f); break;
                    case 3: Move(z - p); Ray(p, P, 27, n * 1.3f); Blast(P, 42, n * .9f); break;
                    case 4: f.Waves = 5; break;
                    case 5: f.Hunt = 4; break;
                    case 6: Anchor(z, 5); break;
                    case 8: case 16: spot = Closest(z, 92)?.Pos ?? z; recast = T + (A == 8 ? 180 : 120); autoEnd = (recast + T) / 2; Show("star", spot); break;
                    case 9: f.Hp = Math.Max(.5f, f.Hp - .5f * (float)Math.Ceiling(f.Hp * .5f)); bloodRush = T + 300; break;
                    case 10: int m = ClearShots(p, z, 54); Ray(p, z, 50, n * (1 + Math.Min(1, .15f * m))); break;
                    case 11: drum = T + 240; break;
                    case 12:
                        var crossed = new HashSet<int>();
                        for (int j = 0; j < 240; j += 6) Later(j + 1, () =>
                        {
                            Show("hook", P, z);
                            foreach (var e in Foes) if (On(e, P, z, 12) && crossed.Add(e.Id)) { Hit(e, 1.5f * n); e.Slow = 2; }
                        }); break;
                    case 13: Blast(p + dir * 44, 72, n, e => { Fx.Shred(e, 4, .25f); Fx.Interrupt(e, .26f); }); break;
                    case 15: Wall(p + dir * 78); break;
                    case 17:
                        Enemy weak = null;
                        foreach (var e in Foes) if (Near(e, p, 225) && (weak == null || e.Hp / e.HpMax < weak.Hp / weak.HpMax)) weak = e;
                        if (weak != null) { Move(weak.Pos - weak.Dir * 20 - p); Hit(weak, 1.8f * n); if (weak.Hp <= 0) f.Cd[1] *= .5f; }
                        else Move(dir * 90);
                        break;
                    case 18:
                        if (pins.Count + souls == 0) Blast(p, 88, 1.4f * n);
                        else { Recall(p, .5f * n); Blast(p, 95, souls * .5f * n); souls = 0; }
                        break;
                    case 19:
                        var victim = Closest(p, 195);
                        if (victim != null)
                        {
                            V center = victim.Pos;
                            float burst = .75f * (victim.Burn * .18f * Atk + victim.Stacks * victim.BleedDamage * victim.Bleed * 2);
                            bool fire = victim.Burn > 0, bleed = victim.Stacks > 0;
                            victim.Burn = victim.Bleed = victim.Stacks = 0; Hit(victim, n + burst);
                            Blast(center, 109, n * .45f, e => { if (e == victim) return; if (fire) Burn(e); if (bleed) Bleed(e); });
                        }
                        break;
                    case 20: Anchor(p, 4); lamp = T + 240; break;
                    case 21: recordLimit = T + 120; recorded = 0; break;
                    case 22:
                        if (b.AnchorLife > 0) { Move(b.Anchor - p); Ray(p, P, 25, 1.8f * n); Anchor(p, 3); }
                        else { spot = z; Anchor(z, 3); recast = T + 180; autoEnd = T + 90; }
                        break;
                }
                if (!automatic) Rule(1, P, null, beforeCost);
                if (!charged && recast == 0 && spinLeft == 0 && !(f.Guard > 0 && guardKind == GuardSource.NativeArt)) EndArt();
                if (W == 23) punch = Math.Min(1.5f, (P - p).Length / 132);
            }
            void TickWovenCharge(bool held)
            {
                int elapsed = T - chargeStart + (held ? 1 : 0);
                f.Charge = Math.Min(1f, elapsed * (R(23) ? 1.67f : 1f) / WeavePlan.ChargeTicks);
                f.SwingAim = Aim;
                if (autoAction ? f.Charge < .5f : held) return;
                var cast = pendingArt;
                cast.Charge = autoAction ? .5f : f.Charge;
                pendingArt = null;
                charged = false;
                f.Charge = 0;
                f.ChargeSlot = -1;
                f.ArtTime = .24f;
                EmitSegment(cast, cast.Root, P, Aim);
            }
            void Release()
            {
                charged = false; f.ChargeSlot = -1; f.ArtTime = .24f; f.SwingAim = Aim;
                float q = f.Charge; f.Charge = 0;
                if (A == 1) Wave(P, Aim, ArtPower * (1.2f + 2 * Math.Min(1, q / 1.2f)), true);
                if (A == 14) Blast(P, 103, ArtPower * (1.5f + Math.Min(2, q)));
                if (A == 23) Ray(P, P + Aim * 139, 35, ArtPower * (!autoAction && q >= .65f && q <= .85f ? 4 : 1.2f));
                EndArt();
            }
            void Spin()
            {
                spinLeft--; spinTick = T + 15; Show("spin", P);
                foreach (var e in Foes) if (Near(e, P, 90)) WeaponHit(e, .6f * (1 + .2f * (b.Level - 1)), false);
                if (spinLeft == 0) EndArt();
            }
            void Recast()
            {
                V p = P; bool expired = T >= recast; recast = 0;
                if (A == 16) { Blast(spot, 90, 3 * ArtPower); EndArt(); return; }
                if (expired) { pendingArt = null; return; }
                Move(spot - P);
                if (A == 8) Blast(P, 79, 1.8f * ArtPower);
                if (A == 22) { Ray(p, P, 24, 1.8f * ArtPower); Anchor(p, 3); }
                EndArt();
                if (W == 23) punch = Math.Min(1.5f, (P - p).Length / 132);
            }
            void Anchor(V p, float time) { extended = false; b.Anchor = p; b.AnchorLife = time; Show("star", p); }
            void Decoy(V p, float time) { b.AfterImage = lure = p; b.Echo = time; lureEnd = T + (int)(60 * time); }
            void Wall(V p) { wall = p; wallEnd = T + (A == 15 ? 240 : 120); Show("crack", p); }
            void Pool(V p, int seconds, bool fire)
            {
                for (int j = 0; j < seconds * 2; j++)
                    Later(1 + j * 30, () => Blast(p, 57, Atk * .24f, e => { if (fire) Burn(e); }));
            }
            void Timers()
            {
                if (track.Length == 0) track = P;
                walk += f.Moving ? f.StatValue(Stat.Speed) * Dt : 0;
                if (bounty > T && f.Kills > recordStart) { Heal(); bounty = 0; }
                b.Sanctuary = false;
                if (b.AnchorLife > 0)
                {
                    b.AnchorLife = Down(b.AnchorLife);
                    if (W == 42 && T % 60 == 0 && (P - b.Anchor).Length < 99 && f.Hp < f.HpMax) { f.RegenCharge += f.HpMax * 2; }
                    if (T % 30 == 0 && A == 6) { var e = Closest(b.Anchor, 100); if (e != null) Bolt(e); }
                    if (lamp > T && (P - b.Anchor).Length < 98) f.Forge.Sanctuary = true;
                }
                if (T == lamp) { Blast(b.Anchor, 100, Math.Min(3 * ArtPower, b.Saved * Atk * 2)); b.Saved = 0; }
                if (T == wallEnd) Blast(wall, 75, Atk * 2.2f);
                if (wallEnd > T && T % 15 == 0) Show("hook", wall + new V(0, 51), wall - new V(0, 51));
                if (b.Echo > 0) b.Echo = Down(b.Echo);
                if (recast > 0 && T % 18 == 0) Show("star", spot, default, 65);
                if (drum > T && T % 48 == drum % 48) { Show("quake", P, default, 42); if (T - lastAttack <= 9) Blast(P, 92, .6f * ArtPower); }
                if (T % 30 == 0) foreach (var e in Foes) if (e.Burn > 0 && burning.Contains(e.Id)) Hit(e, .09f * Atk);
            }
            public void Lure()
            {
                if (lureEnd <= T) return;
                foreach (var e in Foes) if (!e.Boss && e.Windup <= 0 && Near(e, lure, 172))
                    { e.Goal = lure; e.Decide = .15f; e.Dir = (lure - e.Pos).Unit; e.Pos = Court.Move(e.Pos, e.Dir * 1.45f, e.Radius); }
            }
            public void Restore()
            {
                if (wallEnd <= T) return;
                foreach (var e in Foes) if (!e.Boss && Math.Abs(e.Pos.X - wall.X) < 22 && Math.Abs(e.Pos.Y - wall.Y) < 53)
                        e.Pos = Court.Move(e.Pos, new V(e.Pos.X > wall.X ? 5 : -5, 0), e.Radius);
            }
        }
    }
}
