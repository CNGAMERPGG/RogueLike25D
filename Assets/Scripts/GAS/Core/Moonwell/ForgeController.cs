using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        sealed partial class ForgeFighter
        {
            int shieldEnd, queuedArt, queuedStep;
            int lastAttack = -180, lastThreat = -120, autoTick, attempts, perfect = -999, nextDepth, bonusHit;
            enum GuardSource { None, NativeArt, Shoulder, Shield, Left, Right }
            GuardSource guardKind;
            int chargeStart, spinLeft, spinTick, instant, rapid, manualParry, autoEnd;
            bool killEvent, autoAction, charged;
            float distance;
            V landing, previousStep;
            int CountNear(float radius)
            {
                int n = 0; foreach (var e in Foes) if (Near(e, P, radius)) n++; return n;
            }
            int Depth(bool attack)
            {
                int n = L(15) ? 5 : L(0) ? 3 : 0;
                bool beat = attack && n > 0 && b.Count % n == 0;
                int d = (L(1) ? (int)Atk / 3 : 0) + (L(2) ? (int)f.StatValue(Stat.Crit) / 2 : 0)
                    + (L(3) ? (int)f.StatValue(Stat.Armor) / 2 : 0) + (L(4) && T - perfect <= 120 ? 12 : 0)
                    + (L(5) && f.Hp <= 2 ? 15 : 0) + (L(6) ? Math.Min(20, CountNear(135) * 5) : 0)
                    + (L(7) ? Math.Min(16, (int)(distance / 33) * 2) : 0) + (L(8) ? (int)f.Fury / 5 : 0)
                    + (L(12) ? (Closest(P)?.Stacks ?? 0) * 5 : 0) + (beat ? n : 0) + nextDepth;
                int total = Math.Min(150, (d + b.Storage) * (beat && L(13) ? n : 1));
                if (attack)
                {
                    b.Storage = L(14) && total < 100 ? Math.Min(40, b.Storage + d / 2) : 0;
                    nextDepth = 0; distance = 0;
                }
                return total;
            }
            bool Danger()
            {
                foreach (var q in s.shots)
                    if ((Court.Nearest(P, q.Pos, q.Pos + q.Dir * (EnemyProfile.ProjectileSpeed * .18f)) - P).Length < 20) return true;
                foreach (var e in Foes) if (e.Windup > 0 && e.Windup < .18f)
                    {
                        foreach (var mark in e.Marks) if ((mark - P).Length < e.ImpactRadius + 12) return true;
                        if (!e.Ranged && Near(e, P, Math.Max(e.SweepRadius, e.Range))) return true;
                    }
                return false;
            }
            bool Chance(bool dodge)
            {
                if (L(19) && ++attempts % 2 != 0) return false;
                if (dodge && L(23) && T - lastAttack >= 120) return true;
                int chance = (!dodge && L(21) ? b.AutoChance : b.CallChance) + Depth(false) / 5 + (L(19) ? 20 : 0) + (L(5) && f.Hp <= 2 ? 10 : 0);
                return s.Roll(100) < Math.Min(90, chance);
            }
            public void Tick(Command cmd, Press edge)
            {
                if ((edge & Press.Weapon) != 0) queuedArt = T + 9;
                if ((edge & Press.Dodge) != 0) queuedStep = T + 7;
                for (int i = 0; i < 5; i++)
                    if (i != 1 || !WovenCharge) f.Cd[i] = Down(f.Cd[i]);
                if (f.Dodges < 2 && f.Cd[4] <= .00001f) f.Cd[4] = ++f.Dodges == 2 ? 0 : f.DodgeInterval;
                f.Stagger = Down(f.Stagger); f.AttackTime = Down(f.AttackTime); f.Dash = Down(f.Dash);
                if (f.Dash <= .000001f)
                {
                    f.Dash = 0;
                    f.WatchDodge = false;
                    if (guardKind != GuardSource.Shoulder) pendingPerfect = null;
                }
                if (f.PerfectGuardTicks > 0) f.PerfectGuardTicks--;
                if (f.Guard > 0 && f.Guard <= Dt + .000001f)
                {
                    f.Guard = 0;
                    FinishGuard(false);
                    guardKind = GuardSource.None;
                }
                else f.Guard = Down(f.Guard);
                f.HitFlash = Down(f.HitFlash); f.ArtTime = Down(f.ArtTime);
                f.ChainWindow = Down(f.ChainWindow); f.SpinTime = Down(f.SpinTime);
                FighterBuffs.Tick(f); s.combat.Vitals.Tick(f);
                if (f.Hp <= 0) return;
                for (int j = jobs.Count - 1; j >= 0; j--) if (jobs[j].due <= T)
                    { var job = jobs[j]; jobs.RemoveAt(j); job.fire(); }
                if (cmd.Aim.Length > .001f) f.Aim = cmd.Aim.Unit;
                Timers();
                if (b.Weave != null) SkillTraitTick(cmd);
                if (b.Weave != null) Gain((b.Loom == null ? 3 : 5 + 2 * b.Loom.Rank(LoomPerk.Recharge)) * Dt);
                if (spinLeft > 0 && T >= spinTick) Spin();
                bool slain = killEvent; killEvent = false;
                if (f.Stagger > 0 && !f.InBasic)
                {
                    if (charged || spinLeft > 0) pendingArt = null;
                    f.Winding = false; f.BasicLength = 0; spinLeft = 0; charged = false; f.ChargeSlot = -1; f.Charge = 0; return;
                }
                var move = cmd.Move.Unit; f.Moving = move.Length > .01f;
                if (f.Moving && f.Stagger <= 0)
                {
                    var old = P;
                    f.Pos = Court.Move(P, move * (Dt * f.StatValue(Stat.Speed) * (charged ? .45f : rapid > T ? 1.45f : 1)));
                    f.Stride += (P - old).Length; distance += (P - old).Length;
                }
                f.Facing = f.Moving && !f.InBasic ? move : Aim;
                bool dodge = queuedStep >= T && (!b.DodgeAuto || b.Parallel);
                bool art = queuedArt >= T && (!b.ArtAuto || b.Parallel);
                if (b.Recall > 0) b.Recall = Down(b.Recall);
                if (dodge && D == 3 && b.Recall > 0) { queuedStep = 0; Move(landing - P); b.Recall = 0; f.Dash = 0; return; }
                if (dodge && f.CanDodge && f.Guard <= 0) { queuedStep = 0; Evade(move, false); return; }
                if (!art && b.DodgeAuto && f.Guard <= 0 && T >= lastThreat + 60 && f.CanDodge && (!S(20) || f.Dodges == 2) && Danger())
                {
                    lastThreat = T;
                    var dir = move.Length > 0 ? move : Side(Aim);
                    if ((Court.Move(P, dir * 82) - P).Length < 36) dir = dir * -1;
                    if ((Court.Move(P, dir * 82) - P).Length >= 36 && Chance(true)) { Evade(dir, true); return; }
                }
                if (charged)
                {
                    if (WovenCharge) { TickWovenCharge((cmd.Buttons & Press.Weapon) != 0); return; }
                    f.Charge = (T - chargeStart) * Dt * (R(23) ? 1.67f : 1);
                    float limit = A == 1 ? 1.2f : A == 14 ? 2 : 1;
                    if (f.Charge >= limit || (autoAction ? f.Charge >= limit * .5f : (cmd.Buttons & Press.Weapon) == 0)) Release();
                    return;
                }

                if (recast > 0 && (art || T >= recast || autoAction && T >= autoEnd)) { queuedArt = 0; Recast(); return; }
                if (f.SpinTime > 0 || f.ArtTime > 0 || f.Guard > 0 && guardKind != GuardSource.Shield) return;
                if (art && Ready(false)) { queuedArt = 0; CastArt(false); return; }
                if (!art && b.ArtAuto && Ready(true) && T >= autoTick && ((L(10) && slain) || (L(21) && CountNear(165) > 0)))
                {
                    autoTick = T + (L(21) ? (int)(b.Card(1).Rate * 60) : 60);
                    if (Chance(false)) { CastArt(true); return; }
                }
                if (f.Winding && f.ElapsedTicks >= WeaponProfile.Of(f.Slots[0], f.ChainStep).Timing.Impact(f.AttackTicks))
                    Strike();
                if (f.Cd[3] > .00001f || f.AttackTime > 0 || (cmd.Buttons & Press.Attack) == 0) return;
                var nextLeft = b.Weave == null ? default : b.Weave.Cards[b.Weave.Serial == 0 ?
                    WeavePlan.First(b.Weave.Cards, b.Loom?.Reverse == true) : b.Weave.Cursor];
                if (nextLeft.Move == WeaveMove.Parry)
                {
                    // A guard starts on the press, not on the weapon's impact frame.
                    if ((edge & Press.Attack) == 0) return;
                    f.BasicLength = 0;
                    f.Cd[3] = WeavePlan.LeftParryCooldown;
                    WeaveStrike();
                    return;
                }
                if (T < recoveryUntil) return;
                var id = f.Slots[0];
                f.ChainStep = f.ChainWindow > 0 ? (f.ChainStep + 1) % WeaponProfile.Count(id) : 0;
                var timing = WeaponProfile.Of(id, f.ChainStep).Timing;
                float rate = b.Card(0).Rate * f.StatValue(Stat.Haste) * .01f * (bloodRush > T ? 1.35f : 1) * (M(9) ? .87f : 1);
                if (b.Weave != null) rate *= BladeRate();
                if (Gift(LoomPerk.Plain) && nextLeft.Mod == WeaveMod.None && nextLeft.Extra == WeaveMod.None) rate *= 1.25f;
                int ticks = Math.Max(timing.Drive + timing.Hold + 3, (int)Math.Round(60 / rate));
                if (b.StarterWeapon)
                {
                    // Scale the complete combo to the card's mean attack speed while preserving
                    // its short cuts, longer finishers and the authored impact/hold frames.
                    int count = WeaponProfile.Count(id), totalFrames = 0;
                    for (int i = 0; i < count; i++) totalFrames += WeaponProfile.Of(id, i).Timing.Length;
                    ticks = timing.Duration(60f * count / (totalFrames * rate));
                }
                b.Count++; b.Depth = Depth(true); f.Winding = true;
                f.Cd[3] = f.BasicLength = f.AttackTime = ticks * Dt; f.ChainWindow = f.Cd[3] + .52f; f.SwingAim = Aim;
                if (K == 5 && f.Dash <= 0 && b.Count % 2 == 1) Guard(GuardSource.Shield, .15f);
                if (instant > T || W == 32 && T % 60 < 12) { instant = 0; Strike(); }
            }
            void Cancel()
            {
                if (f.InBasic || f.Winding) f.Cd[3] = f.AttackTime = f.BasicLength = 0;
                f.Winding = false; f.ChainWindow = 0;
            }
            void Guard(GuardSource kind, float time)
            {
                // Taking a stance ends a dodge. Never credit both for one hit.
                f.Dash = 0; f.WatchDodge = false; pendingPerfect = null;
                guardKind = kind;
                int slot = kind == GuardSource.Left ? 3 :
                    kind == GuardSource.NativeArt || kind == GuardSource.Right ? 1 : -1;
                f.BeginGuard(slot, time);
            }
            public void Feedback()
            {
                int n = s.cues.Count;
                for (int i = 0; i < n; i++)
                {
                    var cue = s.cues[i]; if (cue.Owner != f.Id) continue;
                    if (cue.Kind == "evade" && f.Dash > 0) ConfirmDodge();
                    if (cue.Kind == "parry")
                    {
                        bool perfectBlock = cue.Value > 0;
                        if (perfectBlock)
                        {
                            perfect = T;
                            if (Gift(LoomPerk.Rewind) && lastWovenArt != null)
                            {
                                var art = lastWovenArt;
                                var facing = f.GuardFacing;
                                Later(1, () => RepeatGroup(art, art.Root, 0, P, facing));
                            }
                        }
                        manualParry = T + 180;
                        if (guardKind == GuardSource.NativeArt || guardKind == GuardSource.Left || guardKind == GuardSource.Right)
                        {
                            if (b.Loom?.IsJourney != true) f.Cd[f.GuardSlot] = 0;
                            if (guardKind != GuardSource.Left) f.ArtTime = 0;
                            Blast(P, 96, guardKind == GuardSource.NativeArt && !b.BasicGuard ? ArtPower * (A == 7 ? 2 : 1.6f) : Atk * 1.25f);
                            FinishGuard(perfectBlock);
                        }
                        if (guardKind == GuardSource.Shoulder)
                        {
                            if (b.Loom == null || !b.Loom.IsJourney && f.ManualDodge) Refund();
                            if (perfectBlock) ConfirmDodge(true);
                            if (S(12)) Ray(P, P + f.GuardFacing * 110, 26, Atk * 1.05f);
                        }
                        if (R(21) && T >= parryHeal) { Heal(); parryHeal = T + 360; }
                        if (W == 17)
                        {
                            if (shieldSpot.Length > 0 && T < shieldEnd) Ray(shieldSpot, P + f.GuardFacing * 92, 25, Atk);
                            if (perfectBlock) { shieldSpot = P; shieldEnd = T + 180; }
                        }
                        if (W == 16 || W == 41) stock = Math.Min(8, stock + 1);
                        guardKind = GuardSource.None;
                    }
                }
            }
            void Refund() { f.Dodges = Math.Min(2, f.Dodges + 1); if (f.Dodges == 2) f.Cd[4] = 0; }
        }
    }
}
