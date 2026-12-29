using System;
using System.Collections.Generic;
using RogueLike25D.Moonwell;

namespace RogueLike25D.GAS
{
    // A board is detached from the active casts. Order is presentation only:
    // 0, 1 and 2 always mean attack, art and dodge in the simulation.
    internal sealed class WeaveDraft
    {
        internal WeaveCard[][] Bars;
        internal int[] Order = { 0, 1, 2 };
        internal int Bar, Slot, Art = -1;
        internal bool ParryAt(int slot) => slot >= 0 && slot < Cards.Length && WeavePlan.CanParry(Cards[slot].Move, Bar, Art);
        internal WeaveCard[] Cards => Bars[Bar];
        internal WeaveCard Selected => Cards[Slot];
        internal string Warning;
        internal int[] Traits = WeaveTraits.Empty();
        internal int TraitBar = -1, TraitSlot;
        internal bool PickingTraits => TraitBar >= 0;

        struct Change
        {
            public WeaveCard[][] Bars;
            public int[] Order, Traits;
            public int Bar, Slot, TraitBar, TraitSlot;
        }
        readonly List<Change> history = new List<Change>();
        internal bool CanUndo => history.Count != 0;

        internal WeaveDraft()
        {
            Bars = new[] { WeavePlan.Default(0), WeavePlan.Default(1), WeavePlan.Default(2) };
        }
        internal WeaveDraft FromLive(ForgeBuild build)
        {
            var next = new WeaveDraft { Order = (int[])Order.Clone(), Bar = Bar, Art = build.Art };
            for (int b = 0; b < 3; b++)
                next.Bars[b] = (WeaveCard[])(build.Bar(b)?.Cards ?? Bars[b]).Clone();
            next.Traits = (int[])build.Traits.Clone();
            next.Slot = Math.Min(Slot, next.Cards.Length - 1);
            return next;
        }
        internal void Select(int bar, int slot)
        {
            Bar = bar; Slot = slot; CloseTraits();
        }
        internal void Undo()
        {
            if (!CanUndo) return;
            var old = history[history.Count - 1];
            history.RemoveAt(history.Count - 1);
            Bars = old.Bars; Order = old.Order; Traits = old.Traits;
            Select(old.Bar, old.Slot);
            TraitBar = old.TraitBar; TraitSlot = old.TraitSlot;
        }

        void Remember()
        {
            if (history.Count == 30) history.RemoveAt(0);
            history.Add(new Change { Bars = Bars, Order = Order, Bar = Bar, Slot = Slot,
                Traits = Traits, TraitBar = TraitBar, TraitSlot = TraitSlot });
        }

        internal void CloseTraits() { TraitBar = -1; TraitSlot = 0; Warning = null; }
        internal void FocusTrait(int bar, int slot)
        {
            if (bar != WeaveTraits.Weapon && bar != Bar) Select(bar, 0);
            TraitBar = bar; TraitSlot = slot; Warning = null;
        }
        internal int TraitAt(int bar, int slot) => Traits[WeaveTraits.Start(bar) + slot];
        internal void EquipTrait(int bar, int slot, int id, bool advance = false)
        {
            int start = WeaveTraits.Start(bar), limit = WeaveTraits.Limit(bar);
            if ((uint)slot >= limit || id < -1 || id >= WeaveTraits.Count(bar)) return;
            int dest = start + slot;
            if (Traits[dest] != id)
            {
                Remember();
                Traits = (int[])Traits.Clone();
                int old = id < 0 ? -1 : Array.IndexOf(Traits, id, start, limit);
                if (old >= 0) Traits[old] = Traits[dest];
                Traits[dest] = id;
            }
            int free = advance ? Array.IndexOf(Traits, -1, start, limit) : -1;
            FocusTrait(bar, free < 0 ? slot : free - start);
        }
        // Suggestions are local to each binding. Fill empty sockets only, with one undo step.
        static readonly int[][] suggestions = {
            new[] { 0, 1 },     // 三叠浪、疾拍
            new[] { 0, 3 },     // 蓄月、月轮
            new[] { 0, 9 },     // 镜返、沾露
            new[] { 0, 4, 15 }  // 透骨钉、霜釉、雪崩
        };
        internal bool HasEmpty => Array.IndexOf(Traits, -1) >= 0;
        internal void FillEmpty()
        {
            if (!HasEmpty) return;
            Remember();
            Traits = (int[])Traits.Clone();
            for (int bar = 0; bar < suggestions.Length; bar++)
            {
                int start = WeaveTraits.Start(bar), limit = WeaveTraits.Limit(bar);
                foreach (int id in suggestions[bar])
                {
                    int free = Array.IndexOf(Traits, -1, start, limit);
                    if (free < 0) break;
                    if (Array.IndexOf(Traits, id, start, limit) < 0) Traits[free] = id;
                }
            }
            Warning = null;
        }

        internal void ClearTraits()
        {
            Remember();
            Traits = (int[])Traits.Clone();
            for (int i = 0; i < WeaveTraits.Limit(TraitBar); i++)
                Traits[WeaveTraits.Start(TraitBar) + i] = -1;
            FocusTrait(TraitBar, 0);
        }

        // Validate both ends before committing a cross-bar drag. Only changed
        // arrays are replaced, so undo never observes a partial swap.
        bool Apply(int bar, int slot, WeaveCard[] cards, int other = -1, WeaveCard[] source = null, int[] order = null)
        {
            if (!WeavePlan.Valid(cards, bar, Art) || (other >= 0 && !WeavePlan.Valid(source, other, Art)))
            {
                Warning = "弹反限左右键起手，原技限右键或空格。两者不能修饰。完美衔接须紧跟对应防御动作。";
                return false;
            }
            Remember();
            Bars = (WeaveCard[][])Bars.Clone();
            Bars[bar] = cards;
            if (other >= 0) Bars[other] = source;
            if (order != null) Order = order;
            Select(bar, slot);
            return true;
        }
        internal void Reorder(int bar, int destination)
        {
            int from = Array.IndexOf(Order, bar), to = Array.IndexOf(Order, destination);
            if (from == to) return;
            int[] result = (int[])Order.Clone();
            int step = to > from ? 1 : -1;
            for (int i = from; i != to; i += step) result[i] = result[i + step];
            result[to] = bar;
            Apply(bar, bar == Bar ? Slot : 0, Bars[bar], order: result);
        }
        internal void Set(WeaveCard[] plan) => Apply(Bar, 0, (WeaveCard[])plan.Clone());
        internal bool Link(WeaveLink link, bool preview)
        {
            var cards = (WeaveCard[])Cards.Clone();
            cards[Slot].Link = link;
            return preview ? WeavePlan.Valid(cards, Bar, Art) : Apply(Bar, Slot, cards);
        }
        internal void Remove()
        {
            if (Cards.Length == 1) return;
            var result = new WeaveCard[Cards.Length - 1];
            Array.Copy(Cards, result, Slot);
            Array.Copy(Cards, Slot + 1, result, Slot, result.Length - Slot);
            if (Selected.Link == WeaveLink.Input && Slot < result.Length) result[Slot].Link = WeaveLink.Input;
            if (Slot > 0 && Slot < result.Length && result[Slot].Link == WeaveLink.Hit)
            {
                if (WeavePlan.CanParry(result[Slot - 1].Move, Bar, Art)) result[Slot].Link = WeaveLink.PerfectParry;
                else if (result[Slot - 1].Move == WeaveMove.Native) result[Slot].Link = WeaveLink.End;
            }
            Apply(Bar, Math.Min(Slot, result.Length - 1), result);
        }
        internal void Modify(int bar, int slot, WeaveMod mod)
        {
            if (slot >= Bars[bar].Length) { Warning = "先放入动作，再添加修饰。"; return; }
            var cards = (WeaveCard[])Bars[bar].Clone();
            cards[slot].Mod = mod;
            Apply(bar, slot, cards);
        }
        internal void Place(int bar, int slot, WeaveMove move)
        {
            var cards = (WeaveCard[])Bars[bar].Clone();
            if (slot == cards.Length)
            {
                if (slot >= WeavePlan.Capacity) return;
                Array.Resize(ref cards, slot + 1);
                cards[slot].Link = AppendLink(cards, bar, slot, move);
            }
            cards[slot].Move = move;
            if (move == WeaveMove.Parry || move == WeaveMove.Native)
                cards[slot] = new WeaveCard(move);
            if (slot + 1 < cards.Length)
            {
                bool guard = WeavePlan.CanParry(move, bar, Art);
                if (guard && cards[slot + 1].Link == WeaveLink.Hit) cards[slot + 1].Link = WeaveLink.PerfectParry;
                if (!guard && cards[slot + 1].Link == WeaveLink.PerfectParry) cards[slot + 1].Link = WeaveLink.End;
            }
            Apply(bar, slot, cards);
        }
        WeaveLink AppendLink(WeaveCard[] cards, int bar, int slot, WeaveMove move)
        {
            if (slot == 0 || move == WeaveMove.Parry || move == WeaveMove.Native) return WeaveLink.Input;
            if (WeavePlan.CanParry(cards[slot - 1].Move, bar, Art)) return WeaveLink.PerfectParry;
            return slot == 1 && cards[0].Move == WeaveMove.Native ? WeaveLink.End : WeaveLink.Input;
        }

        internal bool CanAddCounter => ParryAt(Slot) && (Slot + 1 == Cards.Length
            ? Cards.Length < WeavePlan.Capacity
            : Cards[Slot + 1].Move != WeaveMove.Native && Cards[Slot + 1].Move != WeaveMove.Parry);
        internal void AddCounter()
        {
            if (!CanAddCounter) return;
            if (Slot + 1 == Cards.Length) { Place(Bar, Slot + 1, WeaveMove.Wave); return; }
            var cards = (WeaveCard[])Cards.Clone();
            cards[Slot + 1].Link = WeaveLink.PerfectParry;
            Apply(Bar, Slot + 1, cards);
        }

        static WeaveCard InSlot(WeaveCard card, WeaveLink link) => new WeaveCard(card.Move, link, card.Mod);

        internal void Move(int from, int index, int bar, int dest)
        {
            var cards = (WeaveCard[])Bars[bar].Clone();
            var item = Bars[from][index];
            if (from == bar)
            {
                // Move the action and its modifier. The trigger belongs to the socket.
                dest = Math.Min(dest, cards.Length - 1);
                int step = dest > index ? 1 : -1;
                for (int i = index; i != dest; i += step)
                    cards[i] = InSlot(cards[i + step], cards[i].Link);
                cards[dest] = InSlot(item, cards[dest].Link);
                Apply(bar, dest, cards);
            }
            else if (dest == cards.Length)
            {
                if (dest >= WeavePlan.Capacity) return;
                Array.Resize(ref cards, dest + 1);
                cards[dest] = InSlot(item, AppendLink(cards, bar, dest, item.Move));
                Apply(bar, dest, cards);
            }
            else
            {
                var source = (WeaveCard[])Bars[from].Clone();
                source[index] = InSlot(cards[dest], item.Link);
                cards[dest] = InSlot(item, cards[dest].Link);
                Apply(bar, dest, cards, from, source);
            }
        }
    }
}
