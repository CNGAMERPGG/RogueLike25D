using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public sealed partial class WeaveLoom
    {
        internal void Seed(int seed) => revision = seed;

        bool Eligible(ForgeBuild b, LoomPerk p, int bar, int slot)
        {
            if ((uint)slot >= Size(bar)) return false;
            int[] row = rows[bar];
            int grade = Grade(bar, slot);
            switch (p)
            {
                case LoomPerk.Temper: return grade == 0;
                case LoomPerk.Gild: return bar < 3 && grade < 4 && gildBar < 0;
                case LoomPerk.Polish: return grade < (IsJourney ? LoomDeal.RewardLimit(Stage) : 4);
                case LoomPerk.Overstep:
                case LoomPerk.Wild: return grade < 4;
                case LoomPerk.First: return slot == 0 && grade < 4;
                case LoomPerk.Last: return slot == row.Length - 1 && grade < 4;
                case LoomPerk.Shift: return slot == row.Length - 1 && Array.Exists(row, x => x != row[slot]);
                case LoomPerk.Advance: return slot > 0 && row[slot] != row[slot - 1];
                case LoomPerk.Reroll: return slot == 0 && Array.Exists(row, x => x != row[0]);
                case LoomPerk.Expand: return bar < 3 && slot == row.Length - 1 && row.Length < WeavePlan.Capacity;
                case LoomPerk.Fuse: return bar < 3 && slot + 1 < row.Length && row[slot] == row[slot + 1] &&
                    grade < 4 && Grade(bar, slot + 1) == grade;
                case LoomPerk.Offer:
                    if (bar >= 3 || row.Length <= 1) return false;
                    for (int j = 0; j < row.Length; j++) if (j != slot && Grade(bar, j) < 4) return true;
                    return false;
                case LoomPerk.Duplicate:
                    if (bar == 3) return false;
                    var cards = b.Bar(bar).Cards;
                    if (slot >= cards.Length || cards.Length == row.Length) return false;
                    var card = cards[slot];
                    if (card.Move == WeaveMove.Refresh) return false;
                    card.Link = WeaveLink.Input;
                    return Grade(bar, cards.Length) >= Need(card);
                default: return false;
            }
        }

        internal int FindTarget(ForgeBuild b, LoomPerk p)
        {
            for (int bar = 0; bar <= 3; bar++)
                for (int slot = 0; slot < Size(bar); slot++)
                    if (Eligible(b, p, bar, slot)) return bar * 100 + slot;
            return -1;
        }

        // Preview and commit must pick the same slots without advancing the combat RNG.
        int Draw(int count)
        {
            revision = unchecked(revision * 1664525 + 1013904223);
            return (int)(((uint)revision >> 8) % count);
        }

        void RemoveSlot(ForgeBuild b, int bar, int slot)
        {
            var row = rows[bar];
            Array.Copy(row, slot + 1, row, slot, row.Length - slot - 1);
            Array.Resize(ref rows[bar], row.Length - 1);
            var cards = b.Bar(bar).Cards;
            if (slot < cards.Length)
            {
                var kept = new List<WeaveCard>(cards);
                kept.RemoveAt(slot);
                if (cards[slot].Link == WeaveLink.Input)
                    while (slot < kept.Count && kept[slot].Link != WeaveLink.Input) kept.RemoveAt(slot);
                b.Bar(bar).Cards = kept.ToArray();
            }
            if (Has(LoomPerk.Restore)) Restored = Math.Min(3, Restored + 1);
        }

        public bool Take(ForgeBuild b, LoomPerk p, int target = -1)
        {
            if (b?.Loom != this || !LoomCards.CanTake(b, p) || target < -1) return false;
            if (LoomCards.Targeted(p))
            {
                if (target == -1) target = FindTarget(b, p);
                int bar = target / 100, i = target % 100;
                if (!Eligible(b, p, bar, i)) return false;
                var row = rows[bar];
                switch (p)
                {
                    case LoomPerk.First:
                    case LoomPerk.Last:
                    case LoomPerk.Polish:
                        row[i] = Math.Min(4, row[i] + (p == LoomPerk.Last ? 2 : 1));
                        break;
                    case LoomPerk.Wild: row[i] = 4; break;
                    case LoomPerk.Overstep: retained[bar * WeavePlan.Capacity + i]++; break;
                    case LoomPerk.Expand: Array.Resize(ref rows[bar], row.Length + 1); break;
                    case LoomPerk.Advance:
                        (row[i], row[i - 1]) = (row[i - 1], row[i]);
                        break;
                    case LoomPerk.Shift:
                        int last = row[i];
                        Array.Copy(row, 0, row, 1, row.Length - 1);
                        row[0] = last;
                        break;
                    case LoomPerk.Reroll:
                        var before = (int[])row.Clone();
                        for (int j = row.Length - 1; j > 0; j--)
                        {
                            int other = Draw(j + 1);
                            (row[j], row[other]) = (row[other], row[j]);
                        }
                        int different = Array.FindIndex(row, x => x != row[0]);
                        bool changed = false;
                        for (int j = 0; j < row.Length; j++) if (before[j] != row[j]) changed = true;
                        if (!changed) (row[0], row[different]) = (row[different], row[0]);
                        break;
                    case LoomPerk.Fuse:
                        row[i]++;
                        RemoveSlot(b, bar, i + 1);
                        break;
                    case LoomPerk.Offer:
                        int best = -1;
                        for (int j = 0; j < row.Length; j++)
                            if (j != i && Grade(bar, j) < 4 && (best < 0 || Grade(bar, j) > Grade(bar, best))) best = j;
                        row[best]++;
                        RemoveSlot(b, bar, i);
                        break;
                    case LoomPerk.Duplicate:
                        var cards = b.Bar(bar).Cards;
                        GrantDuplicate(cards[i]);
                        Array.Resize(ref cards, cards.Length + 1);
                        cards[cards.Length - 1] = cards[i];
                        cards[cards.Length - 1].Link = WeaveLink.Input;
                        b.Bar(bar).Cards = cards;
                        break;
                }
            }
            else if (p == LoomPerk.Temper)
            {
                foreach (int[] row in rows)
                    for (int j = 0; j < row.Length; j++) if (row[j] == 0) row[j] = 1;
            }
            else if (p == LoomPerk.Gild)
            {
                var choices = new List<int>();
                for (int bar = 0; bar < 3; bar++)
                    for (int i = 0; i < Size(bar); i++) if (Grade(bar, i) < 4) choices.Add(100 * bar + i);
                int chosen = choices[Draw(choices.Count)];
                gildBar = chosen / 100; gildSlot = chosen % 100; gildFresh = true;
            }
            ranks[(int)p]++;
            if (LoomCards.Targeted(p) || p == LoomPerk.Reverse) Adapt(b);
            return true;
        }
    }
}
