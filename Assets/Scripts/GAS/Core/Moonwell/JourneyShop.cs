using System;

namespace RogueLike25D.Moonwell
{
    public sealed partial class WeaveLoom
    {
        // The inventory belongs to the run. ForgeBuild.Traits is only the equipped subset.
        int[][] ownedTraits = { Array.Empty<int>(), Array.Empty<int>(), Array.Empty<int>(), Array.Empty<int>() };
        int weaponGift = -1;

        // Each entry is the first shop stage for the corresponding stable, pool-local ID.
        static readonly byte[][] shelves =
        {
            new byte[] { 6, 6, 3, 17, 1, 1, 1, 11, 1, 3, 3, 11, 17, 6, 3, 11 },
            new byte[] { 6, 11, 1, 6, 11, 17, 1, 1, 6, 11, 17, 3, 3, 1, 6, 3 },
            new byte[] { 1, 3, 6, 6, 1, 3, 3, 11, 1, 1, 11, 6, 11, 17, 3, 17 }
        };
        static readonly byte[] weaponShelves = { 1, 3, 6, 11, 17 };

        public static int WeaponTrait(int family) => (uint)family < styles.Length ? 16 + styles[family] : -1;

        static int SaleStage(int bar, int id)
        {
            if ((uint)bar > WeaveTraits.Weapon || (uint)id >= WeaveTraits.Count(bar)) return 0;
            if (bar == WeaveTraits.Weapon) return weaponShelves[TraitGrade(bar, id)];
            return id < shelves[bar].Length ? shelves[bar][id] : 0;
        }

        public bool OnSale(int bar, int id)
        {
            if (bar == MoveShelf || bar == ModShelf) return CanAddCopy(bar, id);
            int from = SaleStage(bar, id);
            return IsJourney && from > 0 && from <= Stage;
        }

        public int TraitPrice(int bar, int id)
        {
            if (bar == MoveShelf || bar == ModShelf)
            {
                if (!ListsComponent(bar, id)) return 0;
                return bar == MoveShelf ? movePrices[MoveGrade((WeaveMove)id)] : modPrices[ModGrade((WeaveMod)id)];
            }
            switch (SaleStage(bar, id))
            {
                case 1: return bar == WeaveTraits.Weapon ? 25 : 25 + 5 * (id % 4);
                case 3: return 35 + 5 * (id % 3);
                case 6: return 50 + 5 * (id % 3);
                case 11: return 65 + 5 * (id % 3);
                case 17: return 85 + 5 * (id % 3);
                default: return 0;
            }
        }

        public int OwnedCount(int bar) => (uint)bar >= ownedTraits.Length ? 0 :
            IsJourney ? ownedTraits[bar].Length : WeaveTraits.Count(bar);

        public bool Stored(ForgeBuild b, int bar, int id) => b?.Loom == this &&
            IsJourney && AllowsTrait(bar, id) && !b.Trait(bar, id);

        public bool BuyTrait(ForgeBuild b, int bar, int id, ref int gold)
        {
            if (b?.Loom != this || !OnSale(bar, id) || AllowsTrait(bar, id)) return false;
            int price = TraitPrice(bar, id);
            if (price <= 0 || gold < price || TraitError(b.Traits) != null) return false;
            if (bar == MoveShelf || bar == ModShelf) AddCopy(bar, id);
            else
            {
                Learn(bar, id);
                TryEquip(b, bar, id);
            }
            gold -= price;
            return true;
        }

        public void GrantWeaponTrait(ForgeBuild b)
        {
            if (!IsJourney || b?.Loom != this) return;
            const int bar = WeaveTraits.Weapon;
            int id = WeaponTrait(b.Family);
            if (id < 0) return;
            if (!AllowsTrait(bar, id)) Learn(bar, id);
            // Keep purchased choices. If the rack is full, only the previous gift
            // may move back into inventory to make room for the new weapon.
            if (!b.Trait(bar, id) && !TryEquip(b, bar, id) && weaponGift >= 0)
            {
                int old = Array.IndexOf(b.Traits, weaponGift, WeaveTraits.Start(bar), WeaveTraits.Limit(bar));
                if (old >= 0) b.Traits[old] = id;
            }
            weaponGift = id;
        }

        void Learn(int bar, int id)
        {
            int count = ownedTraits[bar].Length;
            Array.Resize(ref ownedTraits[bar], count + 1);
            ownedTraits[bar][count] = id;
        }

        // Prefer the smallest fitting empty socket. A manually placed low-tier trait
        // may move down to free a higher socket. Each recursion strictly lowers need.
        bool TryEquip(ForgeBuild b, int bar, int id)
        {
            int start = WeaveTraits.Start(bar), size = WeaveTraits.Limit(bar);
            int need = TraitGrade(bar, id), best = -1, lowest = int.MaxValue;
            for (int i = 0; i < size; i++)
            {
                int grade = bar == WeaveTraits.Weapon ? Grade(bar, i) : 0;
                if (b.Traits[start + i] >= 0 || grade < need || grade >= lowest) continue;
                best = start + i;
                lowest = grade;
            }
            if (best >= 0)
            {
                b.Traits[best] = id;
                return true;
            }
            if (need == 0) return false;
            for (int i = 0; i < size; ++i)
            {
                int occupant = b.Traits[start + i];
                if (occupant < 0 || Grade(bar, i) < need || TraitGrade(bar, occupant) >= need) continue;
                if (!TryEquip(b, bar, occupant)) continue;
                b.Traits[start + i] = id;
                return true;
            }
            return false;
        }
    }
}
