using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        internal bool EditWeave(int owner, WeaveCard[] cards)
        {
            var build = players.Find(x => x.Id == owner)?.Forge;
            return EditWeave(owner, cards, build?.WeaveArt?.Cards ?? WeavePlan.Default(1),
                build?.WeaveStep?.Cards ?? WeavePlan.Default(2));
        }

        internal bool EditWeave(int owner, WeaveCard[] left, WeaveCard[] right, WeaveCard[] dash)
        {
            return EditWeave(owner, left, right, dash, players.Find(x => x.Id == owner)?.Forge?.Traits);
        }

        internal bool EditWeave(int owner, WeaveCard[] left, WeaveCard[] right, WeaveCard[] dash, int[] traits)
        {
            if (phase != Phase.Battle && phase != Phase.Cleared) return false;
            if (!WeaveTraits.Valid(traits)) return false;
            var build = players.Find(x => x.Id == owner)?.Forge;
            if (build == null) return false;
            var loom = build.Loom;
            if (loom != null)
            {
                if (loom.Error(left, 0, build.Art) != null || loom.Error(right, 1, build.Art) != null ||
                    loom.Error(dash, 2, build.Art) != null || loom.TraitError(traits) != null ||
                    loom.StockError(new[] { left, right, dash }) != null) return false;
            }
            else if (!WeavePlan.Valid(left) || !WeavePlan.Valid(right, 1, build.Art) || !WeavePlan.Valid(dash, 2)) return false;

            // Validate the complete edit before touching the host's plans. Keep
            // untouched bars live, including their cursors and in-flight cues.
            build.Traits = (int[])traits.Clone();
            build.Weave = Revised(build.Weave, left, loom, loom?.Reverse == true);
            build.WeaveArt = Revised(build.WeaveArt, right, loom, false);
            build.WeaveStep = Revised(build.WeaveStep, dash, loom, false);
            return true;
        }

        static WeaveState Revised(WeaveState state, WeaveCard[] cards, WeaveLoom loom, bool reverse)
        {
            if (state != null && state.Cards.Length == cards.Length)
            {
                int i = 0;
                for (; i < cards.Length; i++)
                {
                    var a = state.Cards[i]; var b = cards[i];
                    if (a.Link != b.Link || a.Move != b.Move || a.Mod != b.Mod || a.Extra != b.Extra) break;
                }
                if (i == cards.Length) return state;
            }
            var result = new WeaveState { Cards = (WeaveCard[])cards.Clone(), Serial = state?.Serial ?? 0 };
            if (loom != null)
            {
                // An edit may change group sizes. Keep completed presses, not a stale slot.
                int count = 0;
                foreach (var card in cards) if (card.Link == WeaveLink.Input) count++;
                result.Cursor = WeavePlan.First(cards, reverse);
                for (int i = result.Serial % count; i > 0; --i)
                    result.Cursor = WeavePlan.Next(cards, result.Cursor, reverse);
            }
            return result;
        }

        sealed partial class ForgeFighter
        {
            // A cast keeps its original plan even if the player edits during flight.
            sealed class CastGroup
            {
                public WeaveState State;
                public WeaveCard[] Plan;
                public int Root, Serial, CounterCost;
                public int Bar, Paid, LoopLeft, Earned;
                public bool Returned, Replica, Automatic, Completed, LoopRequested;
                public bool Step => Bar == 2;
                public float Reach, Charge;
            }

            sealed class Segment
            {
                public CastGroup Cast;
                public int Index, Pending;
                public bool Fired, Split, Bounced, Chained, Branched;
                public bool Has(WeaveMod mod) => Card.Mod == mod || Card.Extra == mod;
                public WeaveCard Card => Cast.Plan[Index];
                public bool First => Index == Cast.Root;
            }

            CastGroup Advance(WeaveState state, bool automatic = false)
            {
                int bar = state == b.Weave ? 0 : state == b.WeaveArt ? 1 : 2;
                bool reverse = bar == 0 && b.Loom?.Reverse == true;
                int root = state.Serial == 0 ? WeavePlan.First(state.Cards, reverse) : state.Cursor;
                state.Cursor = WeavePlan.Next(state.Cards, root, reverse);
                state.Last = root; state.LastTick = T; state.Serial++; state.Fallback = false;
                return new CastGroup
                {
                    State = state, Root = root, Serial = state.Serial,
                    Bar = bar, Plan = state.Cards, LoopLeft = 2, Automatic = automatic,
                    Reach = state == b.WeaveArt && b.Trait(1, 3) ? 1.3f : 1f
                };
            }

            void WeaveStrike()
            {
                var cast = Advance(b.Weave);
                if (b.Loom != null)
                {
                    if (!TryCast(cast, cast.Root, 0, P, Aim)) { NativeStrike(null); return; }
                    if (Gift(LoomPerk.Parallel) && cast.Plan[cast.Root].Move != WeaveMove.Parry &&
                        cast.State.Cursor != cast.Root)
                        RepeatGroup(cast, cast.State.Cursor, 0, P, Aim);
                    return;
                }
                int cost = WeavePlan.Cost(cast.Plan, cast.Root);
                if (WeavePlan.OnCounter(cast.Plan, cast.Root))
                {
                    cast.CounterCost = cost;
                    cost = 0;
                }
                if (f.Fury < cost)
                {
                    cast.State.Fallback = true;
                    NativeStrike(null);
                    return;
                }
                f.Fury -= cost;
                EmitSegment(cast, cast.Root, P, Aim);
            }

            // Native actions have their own timing. A charge releases on button
            // up, a recast resolves at its destination, and a spin must finish.
            CastGroup pendingArt, pendingPerfect, pendingGuard;

            void FinishGuard(bool perfectBlock)
            {
                var cast = pendingGuard;
                pendingGuard = null;
                if (cast == null) return;
                bool conditional = WeavePlan.OnCounter(cast.Plan, cast.Root);
                if (conditional)
                {
                    if (!perfectBlock) return;
                    if (cast.CounterCost > 0 && f.Fury < cast.CounterCost)
                    {
                        cast.State.Fallback = true;
                        return;
                    }
                    f.Fury -= cast.CounterCost;
                }
                Link(new Segment { Cast = cast, Index = cast.Root },
                    conditional ? WeaveLink.PerfectParry : WeaveLink.End, P, f.GuardFacing);
            }

            void NativeCue(CastGroup cast)
            {
                s.Emit("weave", P, P + Aim, (int)WeaveMove.Native, f.Id, cast.Root);
            }
            void EndArt()
            {
                var cast = pendingArt;
                pendingArt = null;
                if (cast != null) Link(new Segment { Cast = cast, Index = cast.Root }, WeaveLink.End, P, Aim);
            }

            void WeaveDodge(bool automatic)
            {
                var cast = Advance(b.WeaveStep, automatic);
                pendingPerfect = null;
                if (cast.Plan[cast.Root].Move == WeaveMove.Native)
                {
                    NativeCue(cast);
                    int next = cast.Root + 1;
                    if (next >= cast.Plan.Length || cast.Plan[next].Link == WeaveLink.Input) return;
                    if (cast.Plan[next].Link == WeaveLink.Perfect)
                    {
                        // A projectile or guard can still confirm this dodge later.
                        pendingPerfect = cast;
                        return;
                    }
                }
                Land(cast);
            }
            void ConfirmDodge(bool shoulder = false)
            {
                perfect = T;
                if (!shoulder)
                {
                    if (W == 22) upper = 3;
                    if (D == 8) instant = T + 120;
                    if (f.ManualDodge && b.Weave != null && b.Loom?.IsJourney != true) Refund();
                    if (f.ManualDodge && S(21) && T >= freeStep)
                    {
                        if (b.Weave == null) Refund(); else Gain(10);
                        freeStep = T + 420;
                    }
                }
                ConfirmStepTraits();
                var cast = pendingPerfect;
                pendingPerfect = null;
                if (cast != null) Land(cast);
            }
            void Land(CastGroup cast)
            {
                if (b.Loom != null)
                {
                    if (cast.Plan[cast.Root].Move != WeaveMove.Native) TryCast(cast, cast.Root, 0, P, Aim);
                    else Link(new Segment { Cast = cast, Index = cast.Root },
                        cast.Plan[cast.Root + 1].Link == WeaveLink.Perfect ? WeaveLink.Perfect : WeaveLink.End, P, Aim);
                    return;
                }
                int cost = WeavePlan.Cost(cast.Plan, cast.Root);
                if (f.Fury < cost)
                {
                    if (cast.State.Serial == cast.Serial) cast.State.Fallback = true;
                    return;
                }
                f.Fury -= cost;
                if (cast.Plan[cast.Root].Move != WeaveMove.Native) EmitSegment(cast, cast.Root, P, Aim);
                else Link(new Segment { Cast = cast, Index = cast.Root }, cast.Plan[cast.Root + 1].Link, P, Aim);
            }

            void EmitSegment(CastGroup cast, int index, V origin, V dir)
            {
                if (cast.Plan[index].Move == WeaveMove.Refresh)
                {
                    // Only a confirmed, manually controlled defence owns this ticket.
                    // Legacy modes already give the refund in their defence handler.
                    if (cast.Automatic || cast.Replica || index != cast.Root + 1) return;
                    if (b.Loom?.IsJourney == true)
                    {
                        if (cast.Step) Refund();
                        else f.Cd[cast.Bar == 0 ? 3 : 1] = 0;
                    }
                    cast.State.Last = index;
                    cast.State.LastTick = T;
                    s.Emit("weave", origin, origin + dir, (int)WeaveMove.Refresh, f.Id, index);
                    Link(new Segment { Cast = cast, Index = index }, WeaveLink.End, origin, dir);
                    return;
                }
                var node = new Segment { Cast = cast, Index = index };
                bool triple = node.Has(WeaveMod.Triple);
                bool echo = node.Has(WeaveMod.Echo);
                bool mirror = Gift(LoomPerk.EchoWorld) && node.Card.Move != WeaveMove.Parry;
                if (node.Has(WeaveMod.Seek))
                {
                    var target = Closest(origin, 330);
                    if (target != null && (target.Pos - origin).Length > 1) dir = (target.Pos - origin).Unit;
                }
                // Even when a group hits many targets, only the first direct hit
                // advances a link. No additional roll for bleed, lightning or splash.
                node.Pending = 1 + (triple ? 2 : 0) + (echo ? 1 : 0) + (mirror ? 1 : 0);
                if (!cast.Replica && cast.State.Serial == cast.Serial) { cast.State.Last = index; cast.State.LastTick = T; }
                s.Emit("weave", origin, origin + dir, (int)node.Card.Move, f.Id, index);
                if (node.First && node.Card.Move == WeaveMove.Parry)
                {
                    pendingGuard = cast;
                    Guard(cast.State == b.Weave ? GuardSource.Left : GuardSource.Right, .5f);
                    return;
                }
                if (b.Loom != null)
                {
                    if (node.Card.Link == WeaveLink.Loop) cast.LoopRequested = true;
                    if (node.First && !cast.Replica && cast.Bar == 1) lastWovenArt = cast;
                    if (Gift(LoomPerk.Invert)) Link(node, WeaveLink.Hit, origin, dir);
                    AddRecovery(cast, node.Card);
                }
                if (!cast.Replica && node.First && node.Card.Move == WeaveMove.Weapon)
                    NativeStrike(node, dir);
                else
                {
                    if (node.First && !cast.Replica) { lastAttack = T; f.SwingAim = dir; }
                    PlayMove(node, origin, dir, 1, true);
                }
                if (triple)
                {
                    var side = Side(dir);
                    PlayMove(node, Court.Move(origin, side * 33, 3, false), (dir + side * .52f).Unit, .5f, false);
                    PlayMove(node, Court.Move(origin, side * -33, 3, false), (dir - side * .52f).Unit, .5f, false);
                }
                if (echo) Later(16, () => PlayMove(node, origin, dir, .68f, false));
                if (mirror) PlayMove(node, origin, dir * -1, .5f, false);
            }

            void Link(Segment node, WeaveLink link, V point, V dir)
            {
                if (b.Loom != null) { ResolveLink(node, link, point, dir); return; }
                int next = node.Index + 1;
                if (node.Fired || next >= node.Cast.Plan.Length || node.Cast.Plan[next].Link != link) return;
                node.Fired = true;
                // Resume on the next tick, after this hit has finished resolving.
                Later(1, () => EmitSegment(node.Cast, next, point, dir));
            }
            void Finish(Segment node, V point, V dir)
            {
                if (--node.Pending != 0) return;
                if (node.Card.Link == WeaveLink.Return && node.Index > 0 && !node.Cast.Replica)
                    RepeatOne(node.Cast, node.Index - 1, point, dir);
                Link(node, WeaveLink.End, point, dir);
            }
            void Contact(Segment node, Enemy enemy, V dir, bool critical)
            {
                if (enemy.Hp > 0)
                {
                    if (node.Has(WeaveMod.Blood)) Bleed(enemy);
                    if (node.Has(WeaveMod.Thunder)) Bolt(enemy);
                    if (node.Has(WeaveMod.Chill)) Cold(enemy);
                    if (!node.Chained && Gift(LoomPerk.ChainReaction) &&
                        (enemy.Shock > 0 || enemy.Frozen > 0 || enemy.Paralyzed > 0))
                    {
                        node.Chained = true;
                        Blast(enemy.Pos, 84, Atk * .54f, Bolt);
                    }
                }
                if (b.Loom != null)
                {
                    if (critical) Link(node, WeaveLink.Crit, enemy.Pos, dir);
                    if (enemy.Hp <= 0) Link(node, WeaveLink.Kill, enemy.Pos, dir);
                    SecondaryHits(node, enemy, dir);
                }
                Link(node, WeaveLink.Hit, enemy.Pos, dir);
            }
            void PlayMove(Segment node, V p, V dir, float strength, bool primary)
            {
                var move = node.Card.Move;
                // Step payloads originate at the destination. Do not add a
                // second lunge or lock the player into a spin after an evade.
                bool player = node.First && primary && !node.Cast.Step && !node.Cast.Replica;
                float area = move == WeaveMove.Weapon ? 1f : node.Cast.Reach;
                bool follow = player && move == WeaveMove.Spin;
                if (node.Has(WeaveMod.Pierce)) area *= 1.25f;
                float scale = strength * (node.First ? 1 : .77f) * AttackBoost(node);
                void Touch(Enemy enemy, float power)
                {
                    if (enemy.Hp <= 0) return;
                    int kills = f.Kills;
                    if (node.First && !node.Cast.Returned && !node.Cast.Replica && (b.Loom == null || primary))
                    {
                        node.Cast.Returned = true;
                        if (move != WeaveMove.Weapon) Gain(5);
                    }
                    bool critical = WeaponHit(enemy, power * scale, false);
                    Contact(node, enemy, dir, critical);
                    if (node.First && !node.Cast.Replica && f.Kills > kills) killEvent = true;
                }
                void Slash(V start, V end, float radius, float power)
                {
                    Show("cut", start, end);
                    foreach (var enemy in Foes) if (On(enemy, start, end, radius)) Touch(enemy, power);
                }
                float reach = area * (move == WeaveMove.Hook ? 158 : move == WeaveMove.Thrust ? 128 : 86);
                V z = Court.Move(p, dir * reach, 4, false);
                switch (move)
                {
                    case WeaveMove.Charge:
                    {
                        float q = node.Cast.Charge;
                        int step = q < .5f ? 0 : 1;
                        float radius = (78 + 42 * q) * area;
                        float arc = (float)Math.Cos(WeaponProfile.Of(Skill.Greatsword, step).HalfAngle);
                        s.Emit("slash", p, p + dir * radius, (int)Skill.Greatsword, f.Id, step);
                        foreach (var e in Foes)
                            if (Near(e, p, radius) && ((e.Pos - p).Unit.Dot(dir) >= arc || (e.Pos - p).Length < 23))
                                Touch(e, 1 + 1.4f * q);
                        if (primary && q >= 1 && !node.Cast.Automatic && !node.Cast.Replica)
                            Link(node, WeaveLink.Charged, p, dir);
                        Finish(node, p, dir);
                        break;
                    }
                    case WeaveMove.Blades:
                    case WeaveMove.Storm:
                    case WeaveMove.Nova:
                    case WeaveMove.BloodMoon:
                        LegendaryMove(node, p, dir, move, area, Touch); break;
                    case WeaveMove.Weapon:
                    case WeaveMove.Sweep:
                        Show("slash", p, z);
                        foreach (var e in Foes) if (Near(e, p, reach) && ((e.Pos - p).Unit.Dot(dir) > .08f || (e.Pos - p).Length < 23))
                                Touch(e, move == WeaveMove.Weapon ? b.Card(0).Power : .90f);
                        Finish(node, z, dir); break;
                    case WeaveMove.Thrust:
                        if (player) Move(dir * 38);
                        Slash(p, z, 15 * area, 1.23f); Finish(node, z, dir); break;
                    case WeaveMove.Spin:
                        if (follow) f.SpinTime = .32f;
                        void Pulse(bool end)
                        {
                            V at = follow ? P : p;
                            Show("weaveSpin", at, at + dir, 80 * area);
                            foreach (var e in Foes) if (Near(e, at, 80 * area)) Touch(e, .49f);
                            if (end) Finish(node, at, dir);
                        }
                        Pulse(false); Later(8, () => Pulse(false)); Later(16, () => Pulse(true)); break;
                    case WeaveMove.Wave:
                        // The existing swept crescent owns collision, occlusion and single-target deduplication.
                        s.crescents.Add(new WaveCast
                        {
                            Source = f,
                            Victims = new HashSet<int>(),
                            Shape = new Crescent { Owner = f.Id, Origin = p, Dir = dir, Distance = 0, Reach = 262 * area, FixedRadius = 42 * area },
                            Contact = e => Touch(e, 1.02f),
                            End = end => Finish(node, end, dir)
                        });
                        Show("wave", p); break;
                    case WeaveMove.Frost:
                        Show("weaveFrost", p, p + dir, 92 * area);
                        foreach (var e in Foes) if (Near(e, p, 92 * area)) { Cold(e); Touch(e, .74f); }
                        Finish(node, p, dir); break;
                    case WeaveMove.Quake:
                        Show("star", p, default, 95 * area);
                        Later(12, () =>
                        {
                            Show("quake", p, default, 95 * area);
                            foreach (var e in Foes) if (Near(e, p, 95 * area)) { Fx.Shred(e, 2, .23f); Touch(e, 1.24f); }
                            Finish(node, p, dir);
                        }); break;
                    case WeaveMove.Hook:
                        Show("hook", p, z);
                        foreach (var e in Foes) if (On(e, p, z, 19 * area))
                            {
                                Touch(e, .82f);
                                if (e.Hp > 0) Push(e, (p - e.Pos).Unit * Math.Min(69, (p - e.Pos).Length));
                            }
                        Finish(node, p, dir); break;
                }
            }
        }
    }
}
