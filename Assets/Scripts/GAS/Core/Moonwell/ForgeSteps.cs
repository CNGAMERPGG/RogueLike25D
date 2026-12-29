using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        sealed partial class ForgeFighter
        {
            int lastStep = -500, healStep, freeStep;
            void Evade(V move, bool automatic)
            {
                float beforeStep = f.Fury;
                bool perfectNow = Danger();
                V p = P, dir = move.Length > .01f ? move : Aim;
                if (D == 7) f.Guard = 0;
                if (charged) pendingArt = null;
                Cancel(); charged = false; f.ChargeSlot = -1; f.Charge = 0;
                if (f.Dodges == 2) f.Cd[4] = f.DodgeInterval;
                f.Dodges--;
                f.Dash = D == 7 ? 0 : D == 8 ? .14f : .2f;
                var enemy = Closest(p, 148);
                float len = (D == 5 ? 132 : D == 7 ? 33 : D == 8 ? 40 : 99) * (S(0) && f.Dodges == 1 ? 1.25f : 1) * (S(18) ? .8f : 1);
                V delta = dir * len;
                if (D == 1)
                {
                    foreach (var e in Foes) if (On(e, p, p + delta, 14)) { delta = e.Pos - p - e.Dir * 30; bonusHit = 40; break; }
                }
                if (D == 2) Decoy(p, 1.5f);
                if (D == 3) b.Recall = 1.2f;
                if (D == 7) Guard(2, .35f);
                if (D == 8 || D == 9) delta = Aim * -len;
                if (D == 10) { if (b.Echo > 0) delta = b.AfterImage - p; Decoy(p, 3); }
                if (D == 11 && b.AnchorLife > 0) { delta = b.Anchor - p; if (!extended) { b.AnchorLife += 1; extended = true; } }
                if (D == 12 && enemy != null) { V arm = p - enemy.Pos; delta = Side(arm) - arm; }
                if (D == 15 && ClearShots(p, p, 91, 1) > 0) { delta = Side(Aim) * len; Ray(p, p + Aim * 220, 15, Atk); }
                if (W == 44 && b.AnchorLife > 0 && T >= swapEnd && dir.Dot((b.Anchor - p).Unit) > .35f)
                { delta = b.Anchor - p; Anchor(p, 5); swapEnd = T + 300; Shield(); }
                Move(delta); V z = P;
                if (D == 7) f.ContactGrace = 0;
                if (D == 9 && (z - p).Length < len * .75f) { Move(Side(Aim) * 66); z = P; f.Dash = .1f; }
                if (D == 4) for (int i = 1; i <= 2; i++) { var q = p + (z - p) * (.45f * i); Later(12 * i, () => Blast(q, 44, .4f * Power, Bolt)); }
                if (D == 5) { Ray(p, z, 24, 0, Cold); Later(53, () => Ray(p, z, 24, 0, e => e.Slow = 1)); }
                if (D == 6) { int n = 0; foreach (var e in Foes) if (On(e, p, z, 21) && e.Burn > 0) n++; Move(dir * (33 * Math.Min(n, 2))); z = P; Ray(p, z, 24, 0, Burn); }
                if (D == 12) { Recall(z, .65f * Atk); if (S(7)) Blast(z, 58, .5f * Atk); }
                if (D == 13) Blast(z, 74, Atk * .8f, e => Fx.Shred(e, 3, .3f));
                if (D == 14)
                {
                    int n = 0; foreach (var e in Foes) if (On(e, p, z, 21)) { Bleed(e); n++; }
                    if (n >= 2 && T >= healStep) { Heal(); healStep = T + 300; }
                }
                if (perfectNow && D != 7)
                {
                    perfect = T; Show("evade", z, p); Gain(10);
                    if (W == 22) upper = 3;
                    if (D == 8) instant = T + 120;
                    if (S(21) && !automatic && T >= freeStep) { Refund(); freeStep = T + 420; }
                }
                if (S(1)) rapid = T + 42;
                if (S(2)) Ray(p, z, 25, 0, e => e.Slow = 1.5f);
                if (S(3)) Blast(p, 59, Atk * .6f);
                if (S(4) && f.Dodges == 0) Gain(12);
                if (S(5)) Ray(p, z, 20, 0, Burn);
                if (S(6)) turn = true;
                if (S(7)) Blast(z, 63, Atk * .65f);
                if (S(8)) lastAttack = T - 60;
                if (S(9)) Blast(z, 72, 0, Cold);
                if (S(10)) Ray(p, z, 22, 0, Bolt);
                if (S(11)) Decoy(p, 1.5f);
                if (S(12)) Ray(p, z, 24, 0, e => Bleed(e));
                if (S(13)) Blast(z, 70, 0, e => Fx.Shred(e, 3, .3f));
                if (S(14)) ClearShots(p, z, 34);
                if (S(15) && T - lastStep < 90 && previousStep.Dot(dir) < -.5f) Ray(p, z, 28, Atk * 1.2f);
                if (S(16)) Later(42, () => Ray(p, z, 27, Atk));
                if (S(17)) f.Cd[1] = Math.Max(0, f.Cd[1] - .6f);
                if (S(19) && landing.Length > 0) Wave(landing, (z - landing).Unit, Atk * .7f);
                if (S(20) && automatic) Gain(8);
                if (S(22)) Blast(z, 74, 0, e => Push(e, (e.Pos - z).Unit * 56));
                if (S(23)) nextDepth += 8;
                if (S(24) && f.Dodges == 0 && f.Fury >= 15) { Shield(); f.Fury -= 15; }
                if (S(25)) foreach (var e in Foes) if (On(e, p, z, 23) && e.Burn > 0) nextCrit = true;
                if (S(26)) { Delay(p, 25, 52, Atk * .6f); Delay(z, 47, 52, Atk * .6f); }
                if (S(27)) restoreHit = true;
                StepTraits(p, z, perfectNow && D != 7);
                if (b.WeaveStep != null) WeaveDodge(perfectNow && D != 7);
                else if (!automatic) Rule(2, P, null, beforeStep);
                lastStep = T; landing = p; previousStep = dir;
            }
            bool extended;
        }
    }
}
