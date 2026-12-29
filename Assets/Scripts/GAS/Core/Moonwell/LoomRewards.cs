using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    // One immutable offer per entry in ForgeBuild.Deals. Keep weapon rolls in
    // the existing private hand so preview, replay and settlement always agree.
    public readonly struct LoomDeal
    {
        readonly int code;
        public const int ScrapGold = 30;
        public LoomDeal(int code) { this.code = code; }
        public bool IsWeapon => code < 0;
        public int Weapon => (~code) / 15;
        public int Variant => (~code) % 3;
        public LoomPerk Perk => (LoomPerk)code;
        public int Grade => IsWeapon ? (~code) / 3 % 5 : LoomCards.Grade(Perk);
        public bool NeedsChoice => IsWeapon || LoomCards.Targeted(Perk);
        public static int RollWeapon(int weapon, int grade, int variant) => ~(weapon * 15 + grade * 3 + variant);

        internal static int RewardLimit(int floor) => floor < 6 ? 1 : floor < 11 ? 2 : floor < 17 ? 3 : 4;
        public static bool CanSmelt(ForgeBuild b, int floor) => b.Loom.IsJourney
            ? floor >= 3 && b.Loom.WeaponGrade < RewardLimit(floor)
            : b.Loom.WeaponGrade < (floor < 10 ? 3 : 4);
        public static int SmithCost(ForgeBuild b, int slot) => slot == 1 ? 30 + 9 * b.Loom.WeaponGrade : 34;

        // The forge works on the lowest non-gold slot first; ties are resolved
        // in physical order, independent of the attack direction.
        public static int PolishSlot(ForgeBuild b, int bar)
        {
            int best = -1, low = b.Loom.IsJourney ? RewardLimit(b.Loom.Stage) : 4;
            for (int i = 0; i < b.Loom.Size(bar); i++)
            {
                int grade = b.Loom.Grade(bar, i);
                if (grade < low) { best = i; low = grade; }
            }
            return best;
        }

        static readonly LoomPerk[] salvage = {
            LoomPerk.Pierce, LoomPerk.Third, LoomPerk.Return, LoomPerk.Delay, LoomPerk.Bounce,
            LoomPerk.Kill, LoomPerk.Crit, LoomPerk.Seek, LoomPerk.Split
        };
        public LoomPerk Salvage(ForgeBuild build)
        {
            for (int j = 0; j < salvage.Length; j++)
            {
                var perk = salvage[(Weapon / 3 + Variant + j) % salvage.Length];
                if (LoomCards.Grade(perk) <= Grade && LoomCards.CanTake(build, perk)) return perk;
            }
            return LoomPerk.Recovery;
        }
    }

    public sealed partial class BladeSession
    {
        static readonly LoomPerk[] loomPerks = (LoomPerk[])Enum.GetValues(typeof(LoomPerk));
        static bool IsAutomation(LoomPerk p) =>
            p == LoomPerk.Signal || p == LoomPerk.Call || p == LoomPerk.Auto;

        int[] DealLoom(ForgeBuild b)
        {
            var offers = new List<int>(3);
            var pool = new List<LoomPerk>();
            bool journey = b.Loom.IsJourney;
            int cap = journey ? LoomDeal.RewardLimit(room) : room < 5 ? 2 : room < 10 ? 3 : 4;
            foreach (var perk in loomPerks)
                if (LoomCards.Grade(perk) <= cap && LoomCards.CanTake(b, perk))
                    pool.Add(perk);

            void Add(LoomPerk perk)
            {
                pool.Remove(perk);
                offers.Add((int)perk);
            }
            void Draw(Predicate<LoomPerk> preferred)
            {
                var choices = pool.FindAll(preferred);
                if (choices.Count == 0) choices = pool;
                if (choices.Count > 0) Add(choices[Roll(choices.Count)]);
                else Weapon();
            }
            void Weapon()
            {
                int grade = journey ? cap : room < 5 ? 2 : room < 10 ? 3 : room < 15 && Roll(100) >= 22 ? 3 : 4;
                bool twins = journey ? room == 20 : room == 15 && b.Loom.Reverse;
                int weapon = journey && room < 6 ? 3 * Roll(5) : Roll(ForgeCatalog.Count(0));
                if (twins) weapon = 3 + Roll(3);
                if (weapon == b.Weapon)
                    weapon = weapon / 3 * 3 + (weapon + 1) % 3;
                offers.Add(LoomDeal.RollWeapon(weapon, grade, twins ? 2 : Roll(3)));
            }

            // The first altar introduces a single editable socket. Leave the starting
            // moves intact for two rooms before the first weapon and its innate effect.
            if (journey && room == 1)
            {
                Draw(p => p == LoomPerk.Polish);
                Draw(p => p == LoomPerk.Training || p == LoomPerk.Refine);
                Draw(p => p == LoomPerk.Recharge || p == LoomPerk.Recovery);
                return offers.ToArray();
            }

            // One improvement to the current build, one new technique and one wildcard.
            Draw(p => LoomCards.Targeted(p) || p == LoomPerk.Refine ||
                p == LoomPerk.Training || p == LoomPerk.Recovery);
            if (journey && (room == 17 || room == 18))
                Draw(p => p == (room == 17 || b.Loom.Has(LoomPerk.Nova) ? LoomPerk.Blades : LoomPerk.Nova));
            else if (!journey && (room == 13 || room == 14))
                Draw(p => p == LoomPerk.Blades || p == LoomPerk.Nova);
            else if (journey && room == 11)
                Draw(p => p == LoomPerk.BloodMoon || p == LoomPerk.Storm);
            else if (journey ? room >= 19 && Roll(100) < 46 :
                room >= 10 && room <= 18 && (room == 10 || room == 15 || Roll(100) < 46))
                Draw(p => p == LoomPerk.Blades || p == LoomPerk.Storm || p == LoomPerk.Nova);
            else
                Draw(p => (int)p >= (int)LoomPerk.Blades && (int)p <= (int)LoomPerk.Loop);
            if (room == (journey ? 6 : 2) && pool.Contains(LoomPerk.Reverse))
                Add(LoomPerk.Reverse);
            else if (journey && (room == 3 || room == 20)) Weapon();
            else if ((!journey || room >= 3) && (rooms.Plan.SkillReward || Roll(100) < 24)) Weapon();
            else if ((b.Loom.Has(LoomPerk.Signal) || b.Loom.Has(LoomPerk.Call)) &&
                pool.Exists(IsAutomation) && Roll(100) < 36) Draw(IsAutomation);
            else if (cap == 4 && Roll(100) < 48) Draw(p => LoomCards.Grade(p) == 4);
            else Draw(p => true);
            return offers.ToArray();
        }

        bool AcceptLoom(Fighter f, LoomDeal deal, int target)
        {
            // Resolve against a private copy. Invalid or stale slot choices
            // never leave the owner's live plan partially changed.
            var b = f.Forge.Copy();
            if (deal.IsWeapon)
            {
                switch (target)
                {
                    case 0:
                        b.Loom.Equip(b, deal.Weapon, deal.Grade, deal.Variant);
                        break;
                    case 1:
                        var reward = deal.Salvage(b);
                        if (!LoomCards.CanTake(b, reward)) f.Gold += LoomDeal.ScrapGold;
                        else if (!b.Loom.Take(b, reward, -1)) return false;
                        break;
                    case 2:
                        if (!LoomDeal.CanSmelt(b, room) || !b.Loom.Smelt(b)) return false;
                        break;
                    default: return false;
                }
            }
            else
            {
                if (target < -1 || (!deal.NeedsChoice && target > 0)) return false;
                if (target >= 0 && deal.NeedsChoice &&
                    (target / 100 > 3 || target % 100 >= b.Loom.Size(target / 100))) return false;
                if (!b.Loom.Take(b, deal.Perk, deal.NeedsChoice ? target : -1)) return false;
            }
            b.Deals = Array.Empty<int>();
            f.Forge = b;
            f.Slots[0] = b.Pose;
            if (rooms.Plan.SkillReward) return Complete(f);
            OrdinaryFork(f);
            return true;
        }

        bool Smith(Fighter f, int slot)
        {
            if (slot > 3) return false;
            int price = LoomDeal.SmithCost(f.Forge, slot);
            if (f.Gold < price) return false;
            var b = f.Forge.Copy();
            if (slot == 1)
            {
                if (!LoomDeal.CanSmelt(b, room) || !b.Loom.Smelt(b)) return false;
            }
            else
            {
                int bar = slot - 1;
                int target = LoomDeal.PolishSlot(b, bar);
                if (target < 0 || !b.Loom.Take(b, LoomPerk.Polish, bar * 100 + target)) return false;
            }
            f.Forge = b;
            f.Gold -= price;
            f.Trained = true;
            return true;
        }
    }
}
