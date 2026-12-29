using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        sealed partial class ForgeFighter
        {
            CastGroup lastWovenArt;
            int focusEnemy = -1, concentration, recoveryUntil;
            bool Gift(LoomPerk perk) => b.Loom != null && b.Loom.Has(perk);

            bool CanPay(int price, bool automatic, bool blood, bool art) =>
                b.HalfHeartsDue(price, f.Fury, f.Hp, automatic, blood, art) >= 0;

            int Pay(int price, bool blood)
            {
                if (blood) f.Hp -= .5f;
                if (price <= 0) return 0;
                if (price > f.Fury && (!Gift(LoomPerk.Debt) || price > f.Fury + 30))
                {
                    int spent = Math.Max(0, (int)f.Fury);
                    f.Hp -= .5f;
                    f.Fury = Math.Min(0, f.Fury);
                    return spent;
                }
                f.Fury -= price;
                return price;
            }

            bool TryCast(CastGroup cast, int index, int bonus, V origin, V dir)
            {
                var card = cast.Plan[index];
                bool blood = card.Move == WeaveMove.BloodMoon;
                int price = b.Loom.Price(cast.Plan, cast.Bar, index);
                if (cast.Replica) price = Math.Max(1, price);
                // Earned quality travels only down the branch that actually fired.
                // Distinct inputs and loop replays start from zero again.
                int earned = Math.Max(cast.Earned, bonus);
                if (!b.Loom.CanFire(cast.Plan, cast.Bar, index, earned) ||
                    !CanPay(price, cast.Automatic, blood, false))
                {
                    if (!cast.Replica && cast.State.Serial == cast.Serial) cast.State.Fallback = true;
                    return false;
                }
                cast.Earned = earned;
                cast.Paid += Pay(price, blood);
                EmitSegment(cast, index, origin, dir);
                return true;
            }

            // A long chain affects the next button press only.
            // It cannot stretch the weapon's actual animation or postpone a dodge.
            void AddRecovery(CastGroup cast, WeaveCard card)
            {
                if (cast.Replica || cast.Step) return;
                int ticks = card.Move == WeaveMove.Wave ? 3 : card.Move == WeaveMove.Thrust ? 6 :
                    card.Move == WeaveMove.Spin ? 12 : card.Move == WeaveMove.Quake ? 15 :
                    (int)card.Move >= (int)WeaveMove.Blades && (int)card.Move <= (int)WeaveMove.Nova ? 18 : 0;
                if (card.Mod == WeaveMod.Triple || card.Extra == WeaveMod.Triple) ticks += 5;
                if (card.Mod == WeaveMod.Echo || card.Extra == WeaveMod.Echo) ticks += 6;
                if (ticks == 0) return;
                if (Gift(LoomPerk.Compress)) ticks = (ticks + 1) / 2;
                if (cast.Bar == 1) f.Cd[1] += ticks * Dt;
                else recoveryUntil = Math.Max(recoveryUntil, T + (int)Math.Round(f.Cd[3] / Dt)) + ticks;
            }

            float AttackBoost(Segment node)
            {
                if (node == null || b.Loom == null) return 1;
                var cast = node.Cast;
                var cards = cast.Plan;
                int active = 0;
                bool linked = false;
                foreach (var c in cards)
                {
                    if (c.Link != WeaveLink.Input) linked = true;
                    if (c.Move != WeaveMove.Weapon || c.Mod != WeaveMod.None ||
                        c.Extra != WeaveMod.None || c.Link != WeaveLink.Input) active++;
                }
                float boost = 1 + .12f * b.Loom.Rank(LoomPerk.Refine) + .12f * b.Loom.Restored;
                if (Gift(LoomPerk.Focus) && active <= 1 && !linked) boost += .6f;
                if (cast.Bar == 0)
                {
                    if (Gift(LoomPerk.Minimal)) boost += .08f * Math.Min(6, Math.Max(0, b.Loom.Size(0) - active));
                    if (node.First && node.Index == WeavePlan.First(cards, b.Loom.Reverse))
                        boost += .20f * b.Loom.Rank(LoomPerk.Training);
                }
                if (Gift(LoomPerk.ResonanceSlot))
                {
                    int i = node.Index, bar = cast.Bar;
                    int grade = b.Loom.Grade(bar, i);
                    if (i > 0 && b.Loom.Grade(bar, i - 1) == grade ||
                        i + 1 < b.Loom.Size(bar) && b.Loom.Grade(bar, i + 1) == grade) boost += .15f;
                }
                if (Gift(LoomPerk.Master) && !linked && node.Card.Move == WeaveMove.Weapon) boost += .4f;
                if (Gift(LoomPerk.Store)) boost += .03f * Math.Max(0, (int)f.Fury / 10);
                return boost;
            }

            void ResolveLink(Segment node, WeaveLink fired, V point, V dir)
            {
                var cast = node.Cast;
                if (node.Fired || cast.Completed) return;
                int next = node.Index + 1;
                if (next >= cast.Plan.Length || cast.Plan[next].Link == WeaveLink.Input)
                {
                    if (fired != WeaveLink.End) return;
                    cast.Completed = true;
                    if (!cast.Replica && next - cast.Root > 1 && Gift(LoomPerk.Dynamo)) Gain(cast.Paid * .25f);
                    if (cast.LoopRequested && cast.LoopLeft > 0)
                        Later(10, () => RepeatGroup(cast, cast.Root, cast.LoopLeft - 1, P, dir));
                    return;
                }

                WeaveLink expected = cast.Plan[next].Link;
                // Count this group's appearances, not the global input number:
                // a three-group bar should be able to use Third in any position.
                if (expected == WeaveLink.Third)
                {
                    int groups = 0;
                    foreach (var c in cast.Plan) if (c.Link == WeaveLink.Input) groups++;
                    if ((1 + (cast.Serial - 1) / groups) % 3 != 0) return;
                }
                bool atEnd = expected == WeaveLink.Delay || expected == WeaveLink.Return ||
                    expected == WeaveLink.Loop || expected == WeaveLink.Third;
                if (expected != fired && !(atEnd && fired == WeaveLink.End)) return;
                node.Fired = true;
                int bonus = WeaveLoom.Bonus(fired);
                // Resolve a defensive refund on the same tick as the incoming hit.
                // A queued dodge or a new guard must never receive the previous ticket.
                if (cast.Plan[next].Move == WeaveMove.Refresh)
                {
                    if (!cast.Automatic && !cast.Replica &&
                        (fired == WeaveLink.PerfectParry || fired == WeaveLink.Perfect))
                        TryCast(cast, next, bonus, point, dir);
                    return;
                }
                Later(expected == WeaveLink.Delay ? 30 : 1, () => TryCast(cast, next, bonus, point, dir));
            }

            void RepeatGroup(CastGroup source, int root, int loops, V p, V dir)
            {
                var card = source.Plan[root];
                if (card.Move == WeaveMove.Native || card.Move == WeaveMove.Parry ||
                    card.Move == WeaveMove.Charge || card.Move == WeaveMove.Refresh) return;
                var copy = new CastGroup
                {
                    State = source.State, Plan = source.Plan, Bar = source.Bar, Serial = source.Serial, Root = root,
                    Reach = source.Reach, Replica = true, Automatic = true, LoopLeft = loops
                };
                TryCast(copy, root, 0, p, dir);
            }

            void RepeatOne(CastGroup source, int index, V p, V dir)
            {
                var card = source.Plan[index];
                if (card.Move == WeaveMove.Native || card.Move == WeaveMove.Parry ||
                    card.Move == WeaveMove.Charge || card.Move == WeaveMove.Refresh) return;
                // Keep the original trigger's grade. Copy the attack body only, no recursion.
                int bonus = source.Earned;
                var copy = new CastGroup
                {
                    State = source.State, Plan = source.Plan, Bar = source.Bar, Serial = source.Serial,
                    Root = index, Reach = source.Reach, Replica = true, Automatic = true, Completed = true
                };
                Later(5, () => TryCast(copy, index, bonus, p, dir));
            }

            void SecondaryHits(Segment node, Enemy enemy, V dir)
            {
                if (!node.Branched && !node.Cast.Replica && node.First && node.Cast.Bar == 0 && Gift(LoomPerk.Branch))
                {
                    node.Branched = true;
                    Wave(P, dir, .7f * Atk);
                }
                if (!node.Split && node.Has(WeaveMod.Split))
                {
                    node.Split = true;
                    var side = Side(dir) * .49f;
                    Wave(enemy.Pos, (dir + side).Unit, .50f * Atk);
                    Wave(enemy.Pos, (dir - side).Unit, .50f * Atk);
                }
                if (!node.Bounced && node.Has(WeaveMod.Bounce))
                {
                    node.Bounced = true;
                    var next = Closest(enemy.Pos, 162, enemy);
                    if (next != null)
                    {
                        Show("cut", enemy.Pos, next.Pos);
                        Hit(next, .85f * Atk);
                    }
                }
            }

            void LegendaryMove(Segment node, V p, V dir, WeaveMove move, float area, Action<Enemy, float> touch)
            {
                if (move == WeaveMove.BloodMoon)
                {
                    s.crescents.Add(new WaveCast
                    {
                        Source = f, Victims = new HashSet<int>(),
                        Shape = new Crescent { Owner = f.Id, Origin = p, Dir = dir, Reach = 295 * area, FixedRadius = 78 * area },
                        Contact = e => { Bleed(e, 2); touch(e, 3.2f); },
                        End = end => Finish(node, end, dir)
                    });
                    Show("wave", p);
                    return;
                }
                V center = Court.Move(p, dir * 83, 4, false);
                if (move == WeaveMove.Nova)
                {
                    float radius = 173 * area;
                    Show("star", center, default, radius);
                    Later(15, () =>
                    {
                        Show("nova", center, default, radius);
                        Show("quake", center, default, radius);
                        foreach (var e in Foes) if (Near(e, center, radius)) touch(e, 5.2f);
                        Finish(node, center, dir);
                    });
                    return;
                }
                bool blades = move == WeaveMove.Blades;
                int count = blades ? 6 : 3;
                var side = Side(dir);
                for (int i = 0; i < count; i++)
                {
                    int beat = i;
                    Later(1 + beat * (blades ? 4 : 10), () =>
                    {
                        float radius = (blades ? 83 : 104) * area;
                        V at = blades ? center + side * ((beat % 3 - 1) * 26) : center;
                        if (blades)
                        {
                            Show("cut", at - dir * 80 + side * 36, at + dir * 52 - side * 23);
                            Show("star", at, default, 28);
                        }
                        else Show("quake", at, default, radius);
                        foreach (var e in Foes) if (Near(e, at, radius))
                        {
                            if (!blades) { Show("cut", at, e.Pos); Bolt(e); }
                            touch(e, blades ? .65f : .64f);
                        }
                        if (beat == count - 1) Finish(node, at, dir);
                    });
                }
            }
        }
    }
}
