using System;

namespace RogueLike25D.Moonwell
{
    // A run owns its slot map and unlocks. The UI only ever edits a detached copy.
    [Serializable]
    public sealed partial class WeaveLoom
    {
        static readonly string[] names = { "普通", "优秀", "稀有", "史诗", "传说" };
        static readonly byte[] moves = { 0, 0, 0, 2, 1, 2, 2, 1, 0, 0, 4, 3, 3, 4, 0, 0 };
        static readonly byte[] mods = { 0, 1, 1, 1, 2, 2, 3, 3, 2, 2 };
        static readonly byte[] links = { 0, 0, 0, 0, 0, 2, 2, 1, 1, 3, 4, 0 };
        static readonly byte[] traits = { 2, 2, 3, 2, 2, 1, 3, 3, 1, 1, 3, 2, 4, 2, 3, 4 };

        public int Stage { get; private set; }
        public bool IsJourney => Stage > 0;
        public bool IsStarter => IsJourney && WeaponGrade == 0;
        public int WeaponGrade { get; private set; }
        public int Variant { get; private set; }
        public int Restored { get; private set; }
        public bool Reverse => Has(LoomPerk.Reverse);
        public int Depth => 3 + Rank(LoomPerk.Deep);
        int[][] rows = new int[4][];
        byte[] ranks = new byte[LoomCards.Count];
        int gildBar = -1, gildSlot = -1;
        int revision;

        public int Rank(LoomPerk p) => (uint)p < ranks.Length ? ranks[(int)p] : 0;
        public bool Has(LoomPerk p) => Rank(p) > 0;
        public static string GradeName(int grade) => (uint)grade < names.Length ? names[grade] : "未开启";
        public int Size(int bar) => (uint)bar < rows.Length ? rows[bar].Length : 0;
        public int Grade(int bar, int slot) => (uint)slot >= Size(bar) ? -1 :
            bar == gildBar && slot == gildSlot ? 4 :
            Math.Min(4, rows[bar][slot] + Mastery(bar, slot));

        public WeaveLoom Copy()
        {
            var copy = (WeaveLoom)MemberwiseClone();
            copy.ownedTraits = Array.ConvertAll(ownedTraits, list => (int[])list.Clone());
            copy.extraMoves = (byte[])extraMoves.Clone();
            copy.extraMods = (byte[])extraMods.Clone();
            copy.retained = (byte[])retained.Clone();
            copy.ranks = (byte[])ranks.Clone();
            copy.rows = Array.ConvertAll(rows, row => (int[])row.Clone());
            return copy;
        }

        public static int MoveGrade(WeaveMove move) => (uint)move < moves.Length ? moves[(int)move] : 5;
        public static int ModGrade(WeaveMod mod) => (uint)mod < mods.Length ? mods[(int)mod] : 5;
        public static int LinkGrade(WeaveLink link) => (uint)link < links.Length ? links[(int)link] : 5;
        public static int TraitGrade(int bar, int id) => bar == 3 && (uint)id < traits.Length ? traits[id] : 0;
        public static int Need(WeaveCard c) => Math.Max(Math.Max(MoveGrade(c.Move), LinkGrade(c.Link)),
            Math.Max(ModGrade(c.Mod), ModGrade(c.Extra)));

        // Stage zero is the unrestricted sandbox. Acquired components still need their own card.
        static readonly byte[] moveStage = { 1, 1, 1, 6, 4, 6, 6, 4, 1, 1 };
        static readonly byte[] modStage = { 1, 1, 4, 4, 8, 8 };
        static readonly byte[] linkStage = { 1, 1, 1, 1, 1 };
        bool Open(int id, byte[] schedule) => !IsJourney || id >= schedule.Length || Stage >= schedule[id];

        public bool AllowsMove(int bar, WeaveMove m)
        {
            if ((uint)bar > 2 || !Allows(m)) return false;
            if (m == WeaveMove.Charge) return bar == 1;
            if (m == WeaveMove.Parry && bar == 0 && IsJourney && Stage < 3) return false;
            if (m == WeaveMove.Refresh) return bar != 0 || Stage >= 3;
            // The journey's innate right action is already represented by the guard tile.
            if (IsJourney && bar == 1 && m == WeaveMove.Native) return false;
            return !(m == WeaveMove.Native && bar == 0 || m == WeaveMove.Parry && bar == 2);
        }

        WeaveMove BasicMove(int bar) => bar == 0 ? WeaveMove.Weapon :
            IsJourney && bar == 1 ? WeaveMove.Parry : WeaveMove.Native;

        public bool AllowsTrait(int bar, int id)
        {
            if ((uint)bar > 3 || (uint)id >= WeaveTraits.Count(bar)) return false;
            return !IsJourney || Array.IndexOf(ownedTraits[bar], id) >= 0;
        }

        public bool Allows(WeaveMove m) => (uint)m < moves.Length && Open((int)m, moveStage) &&
            ((int)m < (int)WeaveMove.Blades || m == WeaveMove.Charge || m == WeaveMove.Refresh || Has(LoomPerk.Blades + ((int)m - (int)WeaveMove.Blades)));
        public bool Allows(WeaveMod m) => (uint)m < mods.Length && Open((int)m, modStage) &&
            ((int)m < (int)WeaveMod.Split || Has(LoomPerk.Split + ((int)m - (int)WeaveMod.Split)));
        public bool Allows(WeaveLink link) => (uint)link < links.Length && Open((int)link, linkStage) &&
            ((int)link < (int)WeaveLink.Crit || link == WeaveLink.Charged || Has(LoomPerk.Crit + ((int)link - (int)WeaveLink.Crit)));

        public static int Bonus(WeaveLink link) =>
            link == WeaveLink.PerfectParry || link == WeaveLink.Perfect ? 2 :
            link == WeaveLink.Kill || link == WeaveLink.Crit || link == WeaveLink.Charged ? 1 : 0;

        // Every payload needs its own socket AND the casting group's entry quality.
        // A conditional bonus lives only on the branch that actually triggered it.
        int Limit(WeaveCard[] cards, int bar, int i, int earned)
        {
            int root = i, possible = 0;
            while (root > 0 && cards[root].Link != WeaveLink.Input)
            {
                possible = Math.Max(possible, Bonus(cards[root].Link));
                root--;
            }
            return Math.Min(Grade(bar, i), Grade(bar, root)) + Math.Min(earned, possible);
        }
        public bool Overflow(WeaveCard[] cards, int bar, int index) =>
            Has(LoomPerk.Overflow) && Need(cards[index]) > Limit(cards, bar, index, 2);
        public bool CanFire(WeaveCard[] cards, int bar, int index, int bonus) =>
            (uint)index < Size(bar) && (uint)index < cards.Length &&
            Need(cards[index]) <= Limit(cards, bar, index, bonus) + (Has(LoomPerk.Overflow) ? 1 : 0);

        public string Error(WeaveCard[] cards, int bar, int art)
        {
            if (!WeavePlan.Valid(cards, bar, art, Depth)) return "检查起手、原技与衔接条件，每组最多 " + Depth + " 招。";
            if (cards.Length > Size(bar)) return "本栏只有 " + Size(bar) + " 格，可在结算时选择扩容。";
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                if (!AllowsMove(bar, c.Move) || !Allows(c.Mod) || !Allows(c.Extra) || !Allows(c.Link)) return "该组件需在本局获得后才能编织。";
                if (c.Extra != WeaveMod.None && !Has(LoomPerk.DoubleMod)) return "需要先获得双重编织。";
                if (!CanFire(cards, bar, i, 2))
                    return $"第 {i + 1} 格阶位不足。本格与起手格取较低者，完美衔接可升两阶。";
            }
            return null;
        }
        public string TraitError(int[] slots)
        {
            if (!WeaveTraits.Valid(slots)) return "检查词条的类型与重复项。";
            for (int bar = 0; bar <= WeaveTraits.Weapon; bar++)
                for (int i = 0; i < WeaveTraits.Limit(bar); i++)
                {
                    int id = slots[WeaveTraits.Start(bar) + i];
                    if (id < 0) continue;
                    if (!AllowsTrait(bar, id)) return "该词条尚未解锁。";
                    if (bar == WeaveTraits.Weapon && Grade(bar, i) < TraitGrade(bar, id))
                        return $"第 {i + 1} 个武器槽阶位不足。";
                }
            return null;
        }

        public int Price(WeaveCard[] cards, int bar, int index)
        {
            var c = cards[index];
            int cost = c.Cost;
            if (Overflow(cards, bar, index)) cost *= 2;
            if (Has(LoomPerk.Resonance))
            {
                int matches = 0;
                for (int j = 0; j < cards.Length; j++) if (j != index)
                {
                    bool Match(WeaveMod m) => m != WeaveMod.None && (int)m <= (int)WeaveMod.Chill &&
                        (cards[j].Mod == m || cards[j].Extra == m);
                    if (Match(c.Mod) || Match(c.Extra)) matches++;
                }
                cost = (cost * (10 - Math.Min(4, matches)) + 9) / 10;
            }
            return cost;
        }
        public int Total(WeaveCard[] cards, int bar, int start, int nativeCost = 0)
        {
            int sum = cards[start].Move == WeaveMove.Native ? nativeCost : Price(cards, bar, start);
            for (int i = start + 1; i < cards.Length && cards[i].Link != WeaveLink.Input; i++) sum += Price(cards, bar, i);
            return sum;
        }
    }
}
