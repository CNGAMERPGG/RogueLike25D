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
            if (build == null || !WeavePlan.Valid(left) || !WeavePlan.Valid(right, 1, build.Art) || !WeavePlan.Valid(dash, 2)) return false;

            // Validate the complete edit before touching the host's plans. Keep
            // untouched bars live, including their cursors and in-flight cues.
            build.Traits = (int[])traits.Clone();
            build.Weave = Revised(build.Weave, left);
            build.WeaveArt = Revised(build.WeaveArt, right);
            build.WeaveStep = Revised(build.WeaveStep, dash);
            return true;
        }

        static WeaveState Revised(WeaveState state, WeaveCard[] cards)
        {
            if (state != null && state.Cards.Length == cards.Length)
            {
                int i = 0;
                for (; i < cards.Length; i++)
                {
                    var a = state.Cards[i]; var b = cards[i];
                    if (a.Link != b.Link || a.Move != b.Move || a.Mod != b.Mod) break;
                }
                if (i == cards.Length) return state;
            }
            return new WeaveState { Cards = (WeaveCard[])cards.Clone(), Serial = state?.Serial ?? 0 };
        }

        sealed partial class ForgeFighter
        {
            // A cast keeps its original plan even if the player edits during flight.
            sealed class CastGroup
            {
                public WeaveState State;
                public WeaveCard[] Plan => State.Cards;
                public int Root, Serial, CounterCost;
                public bool Returned, Step;
                public float Reach;
            }

            sealed class Segment
            {
                public CastGroup Cast;
                public int Index, Pending;
                public bool Fired;
                public WeaveCard Card => Cast.Plan[Index];
                public bool First => Index == Cast.Root;
            }

            CastGroup Advance(WeaveState state)
            {
                int root = state.Cursor;
                state.Cursor = WeavePlan.Next(state.Cards, root);
                state.Last = root; state.LastTick = T; state.Serial++; state.Fallback = false;
                return new CastGroup
                {
                    State = state, Root = root, Serial = state.Serial,
                    Step = state == b.WeaveStep,
                    Reach = state == b.WeaveArt && b.Trait(1, 3) ? 1.3f : 1f
                };
            }

            void WeaveStrike()
            {
                var cast = Advance(b.Weave);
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
                    if (f.Fury < cast.CounterCost)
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

            void WeaveDodge()
            {
                var cast = Advance(b.WeaveStep);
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
                    if (f.ManualDodge && b.Weave != null) Refund();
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
                var node = new Segment { Cast = cast, Index = index };
                var mod = node.Card.Mod;
                // Even when a group hits many targets, only the first direct hit
                // advances a link. No additional roll for bleed, lightning or splash.
                node.Pending = mod == WeaveMod.Triple ? 3 : mod == WeaveMod.Echo ? 2 : 1;
                if (cast.State.Serial == cast.Serial) { cast.State.Last = index; cast.State.LastTick = T; }
                s.Emit("weave", origin, origin + dir, (int)node.Card.Move, f.Id, index);
                if (node.First && node.Card.Move == WeaveMove.Parry)
                {
                    pendingGuard = cast;
                    Guard(cast.State == b.Weave ? GuardSource.Left : GuardSource.Right, .5f);
                    return;
                }
                if (node.First && node.Card.Move == WeaveMove.Weapon)
                    NativeStrike(node);
                else
                {
                    if (node.First) { lastAttack = T; f.SwingAim = dir; }
                    PlayMove(node, origin, dir, 1, true);
                }
                if (mod == WeaveMod.Triple)
                {
                    var side = Side(dir);
                    PlayMove(node, Court.Move(origin, side * 33, 3, false), (dir + side * .52f).Unit, .5f, false);
                    PlayMove(node, Court.Move(origin, side * -33, 3, false), (dir - side * .52f).Unit, .5f, false);
                }
                if (mod == WeaveMod.Echo) Later(16, () => PlayMove(node, origin, dir, .68f, false));
            }

            void Link(Segment node, WeaveLink link, V point, V dir)
            {
                int next = node.Index + 1;
                if (node.Fired || next >= node.Cast.Plan.Length || node.Cast.Plan[next].Link != link) return;
                node.Fired = true;
                // Resume on the next tick, after this hit has finished resolving.
                Later(1, () => EmitSegment(node.Cast, next, point, dir));
            }
            void Finish(Segment node, V point, V dir)
            {
                if (--node.Pending == 0) Link(node, WeaveLink.End, point, dir);
            }
            void Contact(Segment node, Enemy enemy, V dir)
            {
                if (enemy.Hp > 0)
                {
                    switch (node.Card.Mod)
                    {
                        case WeaveMod.Blood: Bleed(enemy); break;
                        case WeaveMod.Thunder: Bolt(enemy); break;
                        case WeaveMod.Chill: Cold(enemy); break;
                    }
                }
                Link(node, WeaveLink.Hit, enemy.Pos, dir);
            }
            void PlayMove(Segment node, V p, V dir, float strength, bool primary)
            {
                var move = node.Card.Move;
                // Step payloads originate at the destination. Do not add a
                // second lunge or lock the player into a spin after an evade.
                bool player = node.First && primary && !node.Cast.Step;
                float area = move == WeaveMove.Weapon ? 1f : node.Cast.Reach;
                bool follow = player && move == WeaveMove.Spin;
                float scale = strength * (node.First ? 1 : .77f);
                void Touch(Enemy enemy, float power)
                {
                    if (enemy.Hp <= 0) return;
                    int kills = f.Kills;
                    if (node.First && !node.Cast.Returned)
                    {
                        node.Cast.Returned = true;
                        if (move != WeaveMove.Weapon) Gain(5);
                    }
                    WeaponHit(enemy, power * scale, false);
                    Contact(node, enemy, dir);
                    if (node.First && f.Kills > kills) killEvent = true;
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
