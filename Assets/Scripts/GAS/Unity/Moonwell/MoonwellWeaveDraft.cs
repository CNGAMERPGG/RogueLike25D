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
        internal int Bar, Slot;
        internal WeaveCard[] Cards => Bars[Bar];
        internal WeaveCard Selected => Cards[Slot];
        internal string Warning;
        readonly List<(WeaveCard[][] Bars, int[] Order, int Bar, int Slot)> history =
            new List<(WeaveCard[][], int[], int, int)>();
        internal bool CanUndo => history.Count != 0;

        internal WeaveDraft()
        {
            Bars = new[] { WeavePlan.Default(0), WeavePlan.Default(1), WeavePlan.Default(2) };
        }
        internal WeaveDraft FromLive(ForgeBuild build)
        {
            var next = new WeaveDraft { Order = (int[])Order.Clone(), Bar = Bar };
            for (int b = 0; b < 3; b++)
                next.Bars[b] = (WeaveCard[])(build.Bar(b)?.Cards ?? Bars[b]).Clone();
            next.Slot = Math.Min(Slot, next.Cards.Length - 1);
            return next;
        }
        internal void Select(int bar, int slot)
        {
            Bar = bar; Slot = slot; Warning = null;
        }
        internal void Undo()
        {
            if (!CanUndo) return;
            var old = history[history.Count - 1];
            history.RemoveAt(history.Count - 1);
            Bars = old.Bars; Order = old.Order; Select(old.Bar, old.Slot);
        }

        // Validate both ends before committing a cross-bar drag. Only changed
        // arrays are replaced, so undo never observes a partial swap.
        bool Apply(int bar, int slot, WeaveCard[] cards, int other = -1, WeaveCard[] source = null, int[] order = null)
        {
            if (!WeavePlan.Valid(cards, bar) || (other >= 0 && !WeavePlan.Valid(source, other)))
            {
                Warning = "无法放入。装备原技只能在右键或空格起手，不能修饰或接命中。完美闪避需接在闪避原技后。";
                return false;
            }
            if (history.Count == 30) history.RemoveAt(0);
            history.Add((Bars, Order, Bar, Slot));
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
            return preview ? WeavePlan.Valid(cards, Bar) : Apply(Bar, Slot, cards);
        }
        internal void Remove()
        {
            if (Cards.Length == 1) return;
            var result = new WeaveCard[Cards.Length - 1];
            Array.Copy(Cards, result, Slot);
            Array.Copy(Cards, Slot + 1, result, Slot, result.Length - Slot);
            if (Selected.Link == WeaveLink.Input && Slot < result.Length) result[Slot].Link = WeaveLink.Input;
            if (Slot > 0 && Slot < result.Length && result[Slot].Link == WeaveLink.Hit && result[Slot - 1].Move == WeaveMove.Native)
                result[Slot].Link = WeaveLink.End;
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
                // Make the first follow-up on an unmodified art or dodge immediately usable.
                if (slot == 1 && cards[0].Move == WeaveMove.Native && move != WeaveMove.Native)
                    cards[slot].Link = WeaveLink.End;
            }
            cards[slot].Move = move;
            if (move == WeaveMove.Native) cards[slot].Mod = WeaveMod.None;
            Apply(bar, slot, cards);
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
                cards[dest] = InSlot(item, dest == 1 && cards[0].Move == WeaveMove.Native && item.Move != WeaveMove.Native
                    ? WeaveLink.End : WeaveLink.Input);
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
