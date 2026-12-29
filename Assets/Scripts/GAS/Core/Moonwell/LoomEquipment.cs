using System;

namespace RogueLike25D.Moonwell
{
    public sealed partial class WeaveLoom
    {
        // Low-to-high, from common to legendary. Each digit is one physical socket.
        // Styles are assigned by weapon family, never by animation duration.
        static readonly string[][] templates =
        {
            new[] { "001", "0112", "02233", "012234", "223344" },      // sword
            new[] { "00001", "000112", "0011223", "00112234", "012223344" }, // twins
            new[] { "01", "012", "123", "1234", "2344" },            // greatsword
            new[] { "11", "12", "223", "234", "344" },              // hammer
            new[] { "010", "0112", "12123", "12134", "23244" }       // spear
        };
        static readonly int[] styles = { 0, 1, 2, 3, 4, 0, 2, 1, 3, 4, 1, 2, 0, 0, 4, 0 };
        int[] PatternFor(int family, int grade, int variant)
        {
            int style = styles[family];
            string pattern = templates[style][grade];
            if (grade == 4 && variant == 2)
            {
                switch (style)
                {
                    case 1: pattern = "0011223444"; break;
                    case 2: pattern = "44"; break;
                    case 3: pattern = "424"; break;
                    default: pattern = "01233444"; break;
                }
            }
            if (grade == 4 && variant == 1 && style == 1) pattern = "000000000004";
            else if (variant == 1)
            {
                // Front-loaded rolls buy an earlier finisher at the expense of sustain.
                pattern = pattern[pattern.Length - 1] + pattern.Substring(0, pattern.Length - 1);
            }
            else if (variant == 2 && grade < 4) pattern = "0" + pattern;
            return Array.ConvertAll(pattern.ToCharArray(), c => IsJourney ? Math.Min(grade, c - '0') : c - '0');
        }
        int[] Sockets(int grade) => IsJourney && grade == 0 ? new[] { 0, 0, 1 } : IsJourney ? new[] { Math.Max(0, grade - 1), grade, grade } :
            new[] { grade <= 2 ? grade : grade - 1,
            Math.Min(4, grade + 1), Math.Min(4, grade + 2) };

        public static WeaveCard[] JourneyDefault(int bar)
        {
            switch (bar)
            {
                case 0:
                    return new[] { new WeaveCard(WeaveMove.Weapon), new WeaveCard(WeaveMove.Weapon),
                        new WeaveCard(WeaveMove.Sweep) };
                case 1:
                    return new[] { new WeaveCard(WeaveMove.Parry),
                        new WeaveCard(WeaveMove.Refresh, WeaveLink.PerfectParry) };
                case 2:
                    return new[] { new WeaveCard(WeaveMove.Native),
                        new WeaveCard(WeaveMove.Refresh, WeaveLink.Perfect) };
                default: throw new ArgumentOutOfRangeException(nameof(bar));
            }
        }

        public static WeaveLoom BeginJourney(ForgeBuild b, int style)
        {
            if (b == null) throw new ArgumentNullException(nameof(b));
            if ((uint)style >= templates.Length) throw new ArgumentOutOfRangeException(nameof(style));
            var loom = new WeaveLoom { Stage = 1 };
            b.Loom = loom;
            b.Weapon = style * 3;
            b.Art = 7;
            b.Step = 0;
            b.Level = b.StepLevel = 1;
            b.Lab = b.Sanctuary = b.UsedManualArt = false;
            b.Split = true;
            b.Storage = b.Count = b.Depth = 0;
            b.Recall = b.Echo = b.AnchorLife = b.Saved = b.GuardMeter = b.MoonCharge = 0;
            b.Traits = WeaveTraits.Empty();
            b.Flow = new RuleState();
            for (int i = 0; i < b.Flow.Rules.Length; i++) b.Flow.Rules[i].Enabled = false;
            b.Mods = new int[11];
            for (int i = 0; i < b.Mods.Length; i++) b.Mods[i] = -1;
            b.Deals = Array.Empty<int>();
            loom.rows[0] = new[] { 0, 0, 1 };
            loom.rows[1] = new int[3];
            loom.rows[2] = new int[3];
            loom.rows[3] = loom.Sockets(0);
            WeaveState Initial(int bar) => new WeaveState { Cards = JourneyDefault(bar) };
            b.Weave = Initial(0);
            b.WeaveArt = Initial(1);
            b.WeaveStep = Initial(2);
            loom.GrantWeaponTrait(b);
            return loom;
        }

        // Grant milestones once, including when a resumed run advances several rooms.
        // A player's own slot improvements never grant the starter weapon its unique passive.
        public void Reach(ForgeBuild b, int room)
        {
            if (!IsJourney || b?.Loom != this || room <= Stage) return;
            int next = Math.Min(RoomPlan.LastRoom, room);
            if (Stage < 3 && next >= 3)
            {
                int tail = Size(0) - 1;
                rows[0][tail] = Math.Max(rows[0][tail], 1);
                rows[3][0] = Math.Max(rows[3][0], 1);
            }
            for (int tier = 1; tier <= 4; tier++)
            {
                int unlock = 3 + (tier - 1) * 5;
                if (Stage >= unlock || next < unlock) continue;
                for (int bar = 1; bar <= 2; bar++)
                {
                    int end = Size(bar) - 1;
                    rows[bar][end] = Math.Max(rows[bar][end], tier);
                    rows[bar][0] = Math.Max(rows[bar][0], Math.Max(1, tier - 1));
                }
            }
            Stage = next;
        }

        public static WeaveLoom Begin(ForgeBuild b)
        {
            var loom = new WeaveLoom { WeaponGrade = 2 };
            b.Loom = loom;
            loom.rows[0] = loom.PatternFor(b.Family, 2, 0);
            loom.rows[1] = b.Card(1).Rate >= 9 ? new[] { 3, 3, 4 } : new[] { 2, 3, 4 };
            loom.rows[2] = b.Card(2).Rate >= 4.5f ? new[] { 3, 3, 4 } : new[] { 2, 3, 4 };
            loom.rows[3] = loom.Sockets(2);
            if (b.Weave == null) b.Weave = new WeaveState { Cards = WeavePlan.Default(0) };
            if (b.WeaveArt == null) b.WeaveArt = new WeaveState { Cards = WeavePlan.Default(1) };
            if (b.WeaveStep == null) b.WeaveStep = new WeaveState { Cards = WeavePlan.Default(2) };
            for (int bar = 0; bar < 3; ++bar)
            {
                var state = b.Bar(bar);
                state.Serial = 0;
                state.Last = -1; state.LastTick = -999; state.Fallback = false;
            }
            loom.Adapt(b);
            return loom;
        }

        // Fit detached groups after equipment changes. Never promote an orphaned payload to a cast.
        void Adapt(ForgeBuild b)
        {
            for (int bar = 0; bar < 3; bar++)
            {
                var state = b.Bar(bar);
                var source = state.Cards ?? WeavePlan.Default(bar);
                if (bar == 1) source = WeavePlan.ForArt(source, b.Art);
                var cards = new WeaveCard[Math.Max(1, Math.Min(Size(bar), source.Length))];
                var basic = new WeaveCard(BasicMove(bar));
                // Reserve the existing defence tiles. Equipment changes can turn several
                // orphaned payloads into starters, but cannot mint free guards or dodges.
                int spare = OwnedMove(basic.Move);
                if (spare != int.MaxValue)
                    spare -= UsedMove(new[] { b.Weave.Cards, b.WeaveArt.Cards, b.WeaveStep.Cards }, basic.Move);
                WeaveCard Fallback() => spare-- > 0 ? basic : new WeaveCard(WeaveMove.Weapon);
                bool orphan = false;
                for (int i = 0; i < cards.Length; ++i)
                {
                    var card = i < source.Length ? source[i] : Fallback();
                    if (card.Link == WeaveLink.Input) orphan = false;
                    if (!Has(LoomPerk.DoubleMod) || !Allows(card.Extra)) card.Extra = WeaveMod.None;
                    if (!Allows(card.Mod)) card.Mod = card.Extra = WeaveMod.None;
                    cards[i] = card;
                    if (!CanFire(cards, bar, i, 2))
                    {
                        cards[i].Extra = WeaveMod.None;
                        if (!CanFire(cards, bar, i, 2)) cards[i].Mod = WeaveMod.None;
                    }
                    if (orphan || !AllowsMove(bar, card.Move) || !Allows(card.Link) || !CanFire(cards, bar, i, 2))
                    {
                        cards[i] = Fallback();
                        orphan = true;
                    }
                }
                if (Error(cards, bar, b.Art) != null) cards = new[] { Fallback() };
                state.Cards = cards;
                state.Last = -1;
                state.Cursor = WeavePlan.First(cards, bar == 0 && Reverse);
            }
            b.Traits = (int[])b.Traits.Clone();
            for (int i = 0; i < Size(3); i++)
            {
                int pos = WeaveTraits.Start(3) + i;
                if (TraitGrade(3, b.Traits[pos]) > Grade(3, i)) b.Traits[pos] = -1;
            }
        }

        // Permanent mastery belongs to a position, even on a subsequently equipped weapon.
        byte[] retained = new byte[4 * WeavePlan.Capacity];
        int Mastery(int bar, int slot) => retained[bar * WeavePlan.Capacity + slot];
        bool gildFresh;
        public void Equip(ForgeBuild b, int weaponId, int grade, int variant)
        {
            if (b.Loom != this || (uint)weaponId >= ForgeCatalog.Count(0) || (uint)grade > 4 || (uint)variant > 2)
                throw new ArgumentOutOfRangeException(nameof(weaponId));
            int best = 0;
            foreach (int n in rows[0]) best = Math.Max(n, best);
            b.Weapon = weaponId;
            b.Storage = b.Count = b.Depth = b.Flow.BasicCount = 0;
            WeaponGrade = grade;
            Variant = variant;
            rows[0] = PatternFor(b.Family, grade, variant);
            rows[3] = Sockets(grade);
            if (Has(LoomPerk.Inherit))
            {
                int tail = Size(0) - 1;
                rows[0][tail] = Math.Max(best, rows[0][tail]);
            }
            if (gildBar == 0 || gildBar == 3) gildBar = -1;
            Adapt(b);
            if (IsJourney) GrantWeaponTrait(b);
        }

        public bool Smelt(ForgeBuild b)
        {
            if (b.Loom != this) return false;
            if (WeaponGrade == 4) return Take(b, LoomPerk.Polish, -1);
            WeaponGrade++;
            var next = PatternFor(b.Family, WeaponGrade, Variant);
            int length = Math.Max(next.Length, rows[0].Length);
            Array.Resize(ref rows[0], length);
            for (int i = 0; i < next.Length; ++i) rows[0][i] = Math.Max(rows[0][i], next[i]);
            var sockets = Sockets(WeaponGrade);
            for (int i = 0; i < sockets.Length; ++i) rows[3][i] = Math.Max(rows[3][i], sockets[i]);
            Adapt(b);
            return true;
        }

        public void EnterRoom(ForgeBuild b)
        {
            if (gildBar >= 0 && !gildFresh)
            {
                gildBar = -1;
                Adapt(b);
            }
            gildFresh = false;
            if (Reverse) b.Weave.Cursor = WeavePlan.First(b.Weave.Cards, true);
        }
    }
}
