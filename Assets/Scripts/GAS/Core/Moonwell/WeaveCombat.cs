using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        internal bool EditWeave(int owner, WeaveCard[] cards)
        {
            if ((phase != Phase.Battle && phase != Phase.Cleared) || !WeavePlan.Valid(cards)) return false;
            var build = players.Find(x => x.Id == owner)?.Forge;
            if (build == null) return false;
            if (build.Weave == null) build.Weave = new WeaveState { Cards = (WeaveCard[])cards.Clone() };
            var state = build.Weave;
            bool changed = state.Cards.Length != cards.Length;
            for (int i = 0; !changed && i < cards.Length; i++)
            {
                var a = state.Cards[i]; var b = cards[i];
                changed = a.Link != b.Link || a.Move != b.Move || a.Mod != b.Mod;
            }
            if (changed)
            {
                state.Cards = (WeaveCard[])cards.Clone();
                state.Cursor = 0; state.Last = -1; state.Fallback = false;
            }
            return true;
        }

        sealed partial class ForgeFighter
        {
            // A cast keeps its original plan even if the player edits during flight.
            sealed class CastGroup
            {
                public WeaveCard[] Plan;
                public int Root, Serial;
                public bool Returned;
            }

            sealed class Segment
            {
                public CastGroup Cast;
                public int Index, Pending;
                public bool Fired;
                public WeaveCard Card => Cast.Plan[Index];
                public bool First => Index == Cast.Root;
            }

            void WeaveStrike()
            {
                var w = b.Weave;
                int start = w.Cursor;
                var cards = w.Cards;
                int price = WeavePlan.Cost(cards, start);
                w.Cursor = WeavePlan.Next(cards, start);
                w.Last = start; w.LastTick = T; w.Serial++;
                w.Fallback = f.Fury < price;
                if (w.Fallback)
                {
                    NativeStrike(null);
                    return;
                }
                f.Fury -= price;
                var chain = new CastGroup { Plan = cards, Root = start, Serial = w.Serial };
                EmitSegment(chain, start, P, Aim);
            }

            void EmitSegment(CastGroup cast, int index, V origin, V dir)
            {
                var node = new Segment { Cast = cast, Index = index };
                var mod = node.Card.Mod;
                // Even when a group hits many targets, only the first direct hit
                // advances a link. No additional roll for bleed, lightning or splash.
                node.Pending = mod == WeaveMod.Triple ? 3 : mod == WeaveMod.Echo ? 2 : 1;
                if (b.Weave.Serial == cast.Serial) { b.Weave.Last = index; b.Weave.LastTick = T; }
                s.Emit("weave", origin, origin + dir, (int)node.Card.Move, f.Id, index);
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
                bool player = node.First && primary;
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
                float reach = move == WeaveMove.Hook ? 158 : move == WeaveMove.Thrust ? 128 : 86;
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
                        Slash(p, z, 15, 1.23f); Finish(node, z, dir); break;
                    case WeaveMove.Spin:
                        if (follow) f.SpinTime = .32f;
                        void Pulse(bool end)
                        {
                            V at = follow ? P : p;
                            Show("weaveSpin", at, at + dir, 80);
                            foreach (var e in Foes) if (Near(e, at, 80)) Touch(e, .49f);
                            if (end) Finish(node, at, dir);
                        }
                        Pulse(false); Later(8, () => Pulse(false)); Later(16, () => Pulse(true)); break;
                    case WeaveMove.Wave:
                        // The existing swept crescent owns collision, occlusion and single-target deduplication.
                        s.crescents.Add(new WaveCast
                        {
                            Source = f,
                            Victims = new HashSet<int>(),
                            Shape = new Crescent { Owner = f.Id, Origin = p, Dir = dir, Distance = 0, Reach = 262, FixedRadius = 42 },
                            Contact = e => Touch(e, 1.02f),
                            End = end => Finish(node, end, dir)
                        });
                        Show("wave", p); break;
                    case WeaveMove.Frost:
                        Show("weaveFrost", p, p + dir, 92);
                        foreach (var e in Foes) if (Near(e, p, 92)) { Cold(e); Touch(e, .74f); }
                        Finish(node, p, dir); break;
                    case WeaveMove.Quake:
                        Show("star", p, default, 95);
                        Later(12, () =>
                        {
                            Show("quake", p, default, 95);
                            foreach (var e in Foes) if (Near(e, p, 95)) { Fx.Shred(e, 2, .23f); Touch(e, 1.24f); }
                            Finish(node, p, dir);
                        }); break;
                    case WeaveMove.Hook:
                        Show("hook", p, z);
                        foreach (var e in Foes) if (On(e, p, z, 19))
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
