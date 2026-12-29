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
        internal WeaveLoom Loom;
        internal bool SecondMod;
        internal int PerkPage = -1;
        internal bool ViewingPerks => PerkPage >= 0;
        internal int Size(int bar) => Loom?.Size(bar) ?? WeavePlan.Capacity;
        internal bool Reverse(int bar) => bar == 0 && Loom?.Reverse == true;
        internal bool DoubleMod => Loom?.Has(LoomPerk.DoubleMod) == true;
        internal int Depth => Loom?.Depth ?? 3;
        internal static bool CanModify(WeaveMove move) => move != WeaveMove.Native && move != WeaveMove.Parry && move != WeaveMove.Refresh;
        internal bool HasModTarget
        {
            get
            {
                foreach (var card in Cards) if (CanModify(card.Move)) return true;
                return false;
            }
        }
        internal int[] Order = { 0, 1, 2 };
        internal int Bar, Slot, Art = -1;
        internal bool ParryAt(int slot) => slot >= 0 && slot < Cards.Length && WeavePlan.CanParry(Cards[slot].Move, Bar, Art);
        internal WeaveCard[] Cards => Bars[Bar];
        internal WeaveCard Selected => Cards[Slot];
        internal string Warning;
        internal int[] Traits = WeaveTraits.Empty();
        int[] liveTraits;
        internal int TraitBar = -1, TraitSlot;
        internal bool PickingTraits => TraitBar >= 0;
        internal int Page => TraitBar == WeaveTraits.Weapon ? TraitBar : Bar;
        internal bool Offers(WeaveMove move) => Loom?.AllowsMove(Bar, move)
            ?? (move != WeaveMove.Native || Bar != 0) && (move != WeaveMove.Parry || Bar != 2);
        internal bool OffersTrait(int bar, int id) => Loom?.AllowsTrait(bar, id) != false;
        // Equipped traits are still owned and can be moved between sockets.
        internal bool SpareTrait(int bar, int id) => OffersTrait(bar, id) &&
            (Loom?.IsJourney != true || Array.IndexOf(Traits, id, WeaveTraits.Start(bar), WeaveTraits.Limit(bar)) < 0);

        // Read the detached draft, not the last submitted build. Both modifier
        // sockets and all three bindings share the same inventory.
        internal int Available(WeaveMove move)
        {
            int count = Loom?.OwnedMove(move) ?? int.MaxValue;
            return count == int.MaxValue ? count : Math.Max(0, count - WeaveLoom.UsedMove(Bars, move));
        }
        internal int Available(WeaveMod mod)
        {
            int count = Loom?.OwnedMod(mod) ?? int.MaxValue;
            return count == int.MaxValue ? count : Math.Max(0, count - WeaveLoom.UsedMod(Bars, mod));
        }

        // Reserve the new opener before filling an orphaned refund behind it.
        // A full rack must still allow replacing a guard with a charged strike.
        internal WeaveMove FollowUp(WeaveMove opener = WeaveMove.Weapon)
        {
            if (Available(WeaveMove.Sweep) > (opener == WeaveMove.Sweep ? 1 : 0)) return WeaveMove.Sweep;
            if (Available(WeaveMove.Thrust) > (opener == WeaveMove.Thrust ? 1 : 0)) return WeaveMove.Thrust;
            return WeaveMove.Weapon;
        }

        internal bool HasTraits(int bar)
        {
            for (int i = 0; i < WeaveTraits.Count(bar); i++)
                if (OffersTrait(bar, i)) return true;
            return false;
        }
        internal void OpenPage(int bar)
        {
            if (bar == WeaveTraits.Weapon) FocusTrait(bar, Math.Max(0, FreeTraitSlot(bar)));
            else Select(bar, bar == Bar ? Slot : 0);
        }

        struct Change
        {
            public WeaveCard[][] Bars;
            public int[] Order, Traits;
            public int Bar, Slot, TraitBar, TraitSlot;
            public bool SecondMod;
        }
        readonly List<Change> history = new List<Change>();
        internal bool CanUndo => history.Count != 0;

        internal WeaveDraft()
        {
            Bars = new[] { WeavePlan.Default(0), WeavePlan.Default(1), WeavePlan.Default(2) };
        }
        internal WeaveDraft FromLive(ForgeBuild build)
        {
            var next = new WeaveDraft { Order = (int[])Order.Clone(), Bar = Bar, Art = build.Art, Loom = build.Loom?.Copy() };
            for (int b = 0; b < 3; b++)
                next.Bars[b] = (WeaveCard[])(build.Bar(b)?.Cards ?? Bars[b]).Clone();
            next.Traits = (int[])build.Traits.Clone();
            next.liveTraits = (int[])next.Traits.Clone();
            next.Slot = Math.Min(Slot, next.Cards.Length - 1);
            return next;
        }
        // Shop purchases change ownership immediately. Bring across only the new
        // auto-equipped items. Keep the draft's manual swaps, removals and bars.
        internal void UpdateInventory(ForgeBuild build)
        {
            var previous = Loom;
            Loom = build.Loom?.Copy();
            Warning = null;
            if (Loom == null) return;
            // Buying more move or modifier copies does not invalidate any undo
            // frame. Rebase only when newly equipped traits change the live rack.
            bool newTrait = liveTraits == null;
            for (int bar = 0; !newTrait && bar <= WeaveTraits.Weapon; bar++)
                newTrait = previous?.OwnedCount(bar) != Loom.OwnedCount(bar);
            if (!newTrait) return;
            history.Clear();
            for (int bar = 0; bar <= WeaveTraits.Weapon; bar++)
            {
                int start = WeaveTraits.Start(bar), count = WeaveTraits.Limit(bar);
                bool untouched = liveTraits != null;
                for (int i = 0; untouched && i < count; i++) untouched = Traits[start + i] == liveTraits[start + i];
                if (untouched)
                {
                    // Core can move an existing low-cost trait to make room.
                    Array.Copy(build.Traits, start, Traits, start, count);
                    continue;
                }
                for (int i = 0; i < count; i++)
                {
                    int id = build.Traits[start + i];
                    if (id < 0 || previous?.AllowsTrait(bar, id) == true ||
                        Array.IndexOf(Traits, id, start, count) >= 0) continue;
                    for (int n = 0; n < count; n++)
                    {
                        int dest = start + (i + n) % count;
                        if (Traits[dest] >= 0) continue;
                        Traits[dest] = id;
                        if (Loom.TraitError(Traits) == null) break;
                        Traits[dest] = -1;
                    }
                }
            }
            liveTraits = (int[])build.Traits.Clone();
        }

        internal void Select(int bar, int slot)
        {
            Bar = bar; Slot = slot; SecondMod = false; CloseTraits();
        }
        internal void Undo()
        {
            if (!CanUndo) return;
            var old = history[history.Count - 1];
            var error = Loom?.StockError(old.Bars) ?? Loom?.TraitError(old.Traits);
            if (error != null) { Warning = error; return; }
            history.RemoveAt(history.Count - 1);
            Bars = old.Bars; Order = old.Order; Traits = old.Traits;
            Select(old.Bar, old.Slot);
            SecondMod = old.SecondMod;
            TraitBar = old.TraitBar; TraitSlot = old.TraitSlot;
        }

        void Remember()
        {
            if (history.Count == 30) history.RemoveAt(0);
            history.Add(new Change { Bars = Bars, Order = Order, Bar = Bar, Slot = Slot,
                Traits = Traits, TraitBar = TraitBar, TraitSlot = TraitSlot, SecondMod = SecondMod });
        }

        internal void CloseTraits() { TraitBar = -1; TraitSlot = 0; PerkPage = -1; Warning = null; }
        internal void FocusTrait(int bar, int slot)
        {
            if (bar != WeaveTraits.Weapon && bar != Bar) Select(bar, 0);
            PerkPage = -1;
            TraitBar = bar; TraitSlot = slot; Warning = null;
        }
        internal int TraitAt(int bar, int slot) => Traits[WeaveTraits.Start(bar) + slot];
        // Keep focus on the current socket if every other empty one would reject
        // all remaining choices. In early rooms only one socket may take a trait.
        internal int FreeTraitSlot(int bar)
        {
            int start = WeaveTraits.Start(bar), limit = WeaveTraits.Limit(bar);
            for (int slot = 0; slot < limit; slot++)
            {
                if (Traits[start + slot] >= 0) continue;
                for (int id = 0; id < WeaveTraits.Count(bar); id++)
                {
                    if (!OffersTrait(bar, id) || Array.IndexOf(Traits, id, start, limit) >= 0) continue;
                    if (bar == WeaveTraits.Weapon && Loom != null && Loom.Grade(bar, slot) < WeaveLoom.TraitGrade(bar, id)) continue;
                    return slot;
                }
            }
            return -1;
        }
        internal void EquipTrait(int bar, int slot, int id, bool advance = false)
        {
            int start = WeaveTraits.Start(bar), limit = WeaveTraits.Limit(bar);
            if ((uint)slot >= limit || id < -1 || id >= WeaveTraits.Count(bar)) return;
            if (id >= 0 && !OffersTrait(bar, id)) return;
            int dest = start + slot;
            if (Traits[dest] != id)
            {
                var next = (int[])Traits.Clone();
                int old = id < 0 ? -1 : Array.IndexOf(next, id, start, limit);
                if (old >= 0) next[old] = next[dest];
                next[dest] = id;
                var error = Loom?.TraitError(next);
                if (error != null) { Warning = "这个词条与槽位不匹配，请换个槽位。"; return; }
                Remember();
                Traits = next;
            }
            int free = advance ? FreeTraitSlot(bar) : -1;
            FocusTrait(bar, free < 0 ? slot : free);
        }
        // Suggestions are local to each binding. Fill empty sockets only, with one undo step.
        static readonly int[][] suggestions = {
            new[] { 0, 1 },     // 三叠浪、疾拍
            new[] { 0, 3 },     // 蓄月、月轮
            new[] { 0, 9 },     // 镜返、沾露
            new[] { 0, 4, 15 }  // 透骨钉、霜釉、雪崩
        };
        internal bool HasEmpty => Array.IndexOf(Traits, -1) >= 0;
        internal void FillEmpty(int only = -1)
        {
            if (!HasEmpty) return;
            var next = (int[])Traits.Clone();
            bool changed = false;
            for (int bar = 0; bar < suggestions.Length; bar++)
            {
                if (only >= 0 && bar != only) continue;
                int start = WeaveTraits.Start(bar), limit = WeaveTraits.Limit(bar);
                for (int slot = start; slot < start + limit; slot++)
                {
                    if (Traits[slot] >= 0) continue;
                    var preferred = suggestions[bar];
                    for (int i = 0; i < preferred.Length + WeaveTraits.Count(bar); i++)
                    {
                        int id = i < preferred.Length ? preferred[i] : i - preferred.Length;
                        if (!OffersTrait(bar, id) || Array.IndexOf(next, id, start, limit) >= 0) continue;
                        next[slot] = id;
                        if (Loom?.TraitError(next) == null) { changed = true; break; }
                        next[slot] = -1;
                    }
                }
            }
            if (changed) { Remember(); Traits = next; }
            Warning = changed ? null : "暂无能补入空槽的词条。";
        }

        internal void ClearTraits()
        {
            Remember();
            Traits = (int[])Traits.Clone();
            for (int i = 0; i < WeaveTraits.Limit(TraitBar); i++)
                Traits[WeaveTraits.Start(TraitBar) + i] = -1;
            FocusTrait(TraitBar, Math.Max(0, FreeTraitSlot(TraitBar)));
        }

        string LaneError(int bar, WeaveCard[] cards)
        {
            if (Loom != null)
            {
                var issue = Loom.Error(cards, bar, Art);
                if (issue != null && cards != null)
                    for (int i = 0; i < cards.Length && i < Size(bar); i++)
                        if (!Loom.CanFire(cards, bar, i, 2))
                            return "第 " + (i + 1) + " 格放不下。换个槽位，或调整这组的起手格。";
                return issue;
            }
            if (!WeavePlan.Valid(cards, bar, Art, Depth))
                return "请检查起手、衔接和修饰。每次按键最多 " + Depth + " 招，原技与弹反不能修饰。";
            return null;
        }

        internal string Check(int bar, WeaveCard[] cards)
        {
            var error = LaneError(bar, cards);
            if (error != null || Loom?.IsJourney != true) return error;
            var next = (WeaveCard[][])Bars.Clone();
            next[bar] = cards;
            return Loom.StockError(next);
        }

        // Validate both ends before committing a cross-bar drag. Only changed
        // arrays are replaced, so undo never observes a partial swap.
        bool Apply(int bar, int slot, WeaveCard[] cards, int other = -1, WeaveCard[] source = null, int[] order = null)
        {
            var next = (WeaveCard[][])Bars.Clone();
            next[bar] = cards;
            if (other >= 0) next[other] = source;
            var error = LaneError(bar, cards) ?? (other >= 0 ? LaneError(other, source) : null) ?? Loom?.StockError(next);
            if (error != null) { Warning = error; return false; }
            Remember();
            Bars = next;
            if (order != null) Order = order;
            Select(bar, slot);
            return true;
        }
        internal void Reorder(int bar, int destination)
        {
            int from = Array.IndexOf(Order, bar), to = Array.IndexOf(Order, destination);
            if (from < 0 || to < 0 || from == to) return;
            int[] result = (int[])Order.Clone();
            int step = to > from ? 1 : -1;
            for (int i = from; i != to; i += step) result[i] = result[i + step];
            result[to] = bar;
            Apply(bar, bar == Bar ? Slot : 0, Bars[bar], order: result);
        }
        internal void Set(WeaveCard[] plan) => Apply(Bar, 0, (WeaveCard[])plan.Clone());
        internal void ResetBar()
        {
            var plan = Loom?.IsJourney == true ? WeaveLoom.JourneyDefault(Bar) : WeavePlan.Default(Bar);
            if (plan.Length > Size(Bar)) Array.Resize(ref plan, Size(Bar));
            if (Check(Bar, plan) != null)
            {
                // Resetting one binding cannot take a limited copy from another.
                if (Bar == 0) plan[plan.Length - 1] = new WeaveCard(WeaveMove.Weapon);
                else plan = new[] { plan[0] };
                if (Check(Bar, plan) != null) plan = new[] { new WeaveCard(WeaveMove.Weapon) };
            }
            Set(plan);
        }
        internal string LinkError(WeaveLink link)
        {
            if (Slot == 0 && link != WeaveLink.Input) return "第一格必须是起手动作。";
            var cards = (WeaveCard[])Cards.Clone();
            cards[Slot].Link = link;
            return LaneError(Bar, cards);
        }
        internal bool Link(WeaveLink link)
        {
            var cards = (WeaveCard[])Cards.Clone();
            cards[Slot].Link = link;
            return Apply(Bar, Slot, cards);
        }
        internal void Remove()
        {
            if (Cards.Length == 1) return;
            if (Slot + 1 < Cards.Length && Cards[Slot + 1].Move == WeaveMove.Refresh)
            {
                Warning = "先替换或拆下后面的刷新，再移除前一招。";
                return;
            }
            if (Bar == 0 && Slot < Cards.Length - 1 && Loom != null)
            {
                // Preserve deliberate gaps and the grade of every later action.
                var sameSlots = (WeaveCard[])Cards.Clone();
                sameSlots[Slot] = new WeaveCard(WeaveMove.Weapon);
                if (sameSlots[Slot + 1].Link == WeaveLink.PerfectParry) sameSlots[Slot + 1].Link = WeaveLink.Input;
                Apply(Bar, Slot, sameSlots);
                return;
            }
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
            if (!CanModify(cards[slot].Move)) { Warning = "请先选择攻击动作，再添加修饰。"; return; }
            bool extra = SecondMod && DoubleMod;
            if (extra && cards[slot].Mod == WeaveMod.None && mod != WeaveMod.None)
            { Warning = "请先放入第一项修饰，再选「二」。"; return; }
            if (mod != WeaveMod.None && mod == (extra ? cards[slot].Mod : cards[slot].Extra))
            { Warning = "同一个动作不能重复使用同一项修饰。"; return; }
            if (extra) cards[slot].Extra = mod;
            else if (mod == WeaveMod.None && cards[slot].Extra != WeaveMod.None)
            {
                cards[slot].Mod = cards[slot].Extra;
                cards[slot].Extra = WeaveMod.None;
            }
            else cards[slot].Mod = mod;
            if (Apply(bar, slot, cards)) SecondMod = extra;
        }
        internal static bool StartsGroup(WeaveMove move) =>
            move == WeaveMove.Parry || move == WeaveMove.Native || move == WeaveMove.Charge;

        static WeaveLink DefenseLink(WeaveMove move, int bar, int art)
        {
            if (bar == 2 && move == WeaveMove.Native) return WeaveLink.Perfect;
            return WeavePlan.CanParry(move, bar, art) ? WeaveLink.PerfectParry : WeaveLink.Input;
        }

        internal int RefreshSlot
        {
            get
            {
                if (!Offers(WeaveMove.Refresh)) return -1;
                int next = DefenseLink(Selected.Move, Bar, Art) != WeaveLink.Input ? Slot + 1 : Slot;
                if (next == 0 || next >= Size(Bar)) return -1;
                if (Available(WeaveMove.Refresh) == 0 && (next >= Cards.Length || Cards[next].Move != WeaveMove.Refresh))
                    return -1;
                var link = DefenseLink(Cards[next - 1].Move, Bar, Art);
                return link != WeaveLink.Input && Loom?.Allows(link) != false ? next : -1;
            }
        }

        internal void Place(int bar, int slot, WeaveMove move)
        {
            var cards = (WeaveCard[])Bars[bar].Clone();
            if (move == WeaveMove.Refresh && slot < cards.Length &&
                DefenseLink(cards[slot].Move, bar, Art) != WeaveLink.Input) slot++;
            if (slot >= Size(bar) || (bar != 0 && slot > cards.Length))
            {
                Warning = "没有空位，选中已有动作即可替换。";
                return;
            }
            if (slot >= cards.Length)
            {
                bool adjacent = slot == cards.Length;
                // Unfilled left slots are ordinary attacks, never skipped combo steps.
                Array.Resize(ref cards, slot + 1);
                if (adjacent) cards[slot].Link = AppendLink(cards, bar, slot, move);
            }
            cards[slot].Move = move;
            if (!CanModify(move)) cards[slot] = new WeaveCard(move);
            if (StartsGroup(move)) cards[slot].Link = WeaveLink.Input;
            if (move == WeaveMove.Refresh)
            {
                var link = slot == 0 ? WeaveLink.Input : DefenseLink(cards[slot - 1].Move, bar, Art);
                if (link == WeaveLink.Input) { Warning = "刷新要接在格挡或闪避后。"; return; }
                cards[slot].Link = link;
            }
            if (slot + 1 < cards.Length)
            {
                // Switching the opener keeps the payload unless its only role was
                // a refund. Provide a playable strike in place of an orphaned refund.
                ref var next = ref cards[slot + 1];
                if (next.Move == WeaveMove.Refresh && DefenseLink(move, bar, Art) == WeaveLink.Input)
                {
                    var attack = FollowUp(move);
                    next = new WeaveCard(attack, AppendLink(cards, bar, slot + 1, attack));
                }
                if (move == WeaveMove.Charge && !StartsGroup(next.Move)) next.Link = WeaveLink.Charged;
                RepairLink(cards, bar, slot + 1);
            }
            Apply(bar, slot, cards);
        }

        void RepairLink(WeaveCard[] cards, int bar, int slot)
        {
            var before = cards[slot - 1].Move;
            ref var card = ref cards[slot];
            if (StartsGroup(card.Move)) { card.Link = WeaveLink.Input; return; }
            var link = card.Link;
            bool onHit = link == WeaveLink.Hit || link == WeaveLink.Crit || link == WeaveLink.Kill;
            if (link == WeaveLink.Charged && before != WeaveMove.Charge ||
                (link == WeaveLink.Perfect || link == WeaveLink.PerfectParry) && link != DefenseLink(before, bar, Art) ||
                onHit && !CanModify(before) ||
                (before == WeaveMove.Refresh || before == WeaveMove.Charge) && (link == WeaveLink.Return || link == WeaveLink.Loop))
                card.Link = AppendLink(cards, bar, slot, card.Move);
        }

        WeaveLink AppendLink(WeaveCard[] cards, int bar, int slot, WeaveMove move)
        {
            if (slot == 0 || StartsGroup(move)) return WeaveLink.Input;
            var before = cards[slot - 1].Move;
            if (before == WeaveMove.Charge) return WeaveLink.Charged;
            if (move == WeaveMove.Refresh) return DefenseLink(before, bar, Art);
            if (WeavePlan.CanParry(before, bar, Art)) return CounterLink();
            if (before == WeaveMove.Native && bar == 2 && Loom?.IsJourney == true && Loom.Allows(WeaveLink.Perfect))
                return WeaveLink.Perfect;
            return (before == WeaveMove.Native || before == WeaveMove.Refresh) && Loom?.Allows(WeaveLink.End) != false
                ? WeaveLink.End : WeaveLink.Input;
        }

        WeaveLink CounterLink() => Loom?.Allows(WeaveLink.PerfectParry) != false ? WeaveLink.PerfectParry :
            Loom.Allows(WeaveLink.End) ? WeaveLink.End : WeaveLink.Input;

        internal bool CanAddCounter => ParryAt(Slot) && Loom?.Allows(WeaveLink.PerfectParry) != false &&
            (Slot + 1 < Cards.Length || Offers(WeaveMove.Wave)) && (Slot + 1 == Cards.Length
            ? Cards.Length < Size(Bar)
            : !StartsGroup(Cards[Slot + 1].Move));
        internal void AddCounter()
        {
            if (!CanAddCounter) return;
            if (Slot + 1 == Cards.Length)
            {
                Place(Bar, Slot + 1, Available(WeaveMove.Wave) > 0 ? WeaveMove.Wave : FollowUp());
                return;
            }
            var cards = (WeaveCard[])Cards.Clone();
            cards[Slot + 1].Link = WeaveLink.PerfectParry;
            Apply(Bar, Slot + 1, cards);
        }

        static WeaveCard InSlot(WeaveCard card, WeaveLink link)
        {
            card.Link = link;
            return card;
        }

        internal void Move(int from, int index, int bar, int dest)
        {
            var cards = (WeaveCard[])Bars[bar].Clone();
            var item = Bars[from][index];
            if (from == bar)
            {
                // Move the action and its modifier. The trigger belongs to the socket.
                if (dest >= Size(bar)) return;
                if (bar == 0 && dest >= cards.Length) Array.Resize(ref cards, dest + 1);
                dest = Math.Min(dest, cards.Length - 1);
                int step = dest > index ? 1 : -1;
                for (int i = index; i != dest; i += step)
                    cards[i] = InSlot(cards[i + step], cards[i].Link);
                cards[dest] = InSlot(item, cards[dest].Link);
                Apply(bar, dest, cards);
            }
            else if (dest >= cards.Length)
            {
                if (dest >= Size(bar) || (bar != 0 && dest > cards.Length)) return;
                bool adjacent = dest == cards.Length;
                Array.Resize(ref cards, dest + 1);
                cards[dest] = InSlot(item, adjacent ? AppendLink(cards, bar, dest, item.Move) : WeaveLink.Input);
                if (Loom?.IsJourney != true) { Apply(bar, dest, cards); return; }
                // An empty destination counts as an exchange with an unmodified basic strike.
                var source = (WeaveCard[])Bars[from].Clone();
                source[index] = new WeaveCard(WeaveMove.Weapon, item.Link);
                Apply(bar, dest, cards, from, source);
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
