using System;

namespace RogueLike25D.Moonwell
{
    // Pool-local IDs are stable. Slot offsets always follow the input binding,
    // never the order in which the player arranges the HUD.
    public static partial class WeaveTraits
    {
        public const int Weapon = 3;
        static ForgeCard[] Pool(int bar)
        {
            switch (bar)
            {
                case 0: return Left;
                case 1: return Right;
                case 2: return Steps;
                case Weapon: return Weapons;
                default: throw new ArgumentOutOfRangeException(nameof(bar));
            }
        }

        public static int Start(int bar) => bar * 2;
        public static int Limit(int bar) => bar == Weapon ? 3 : 2;
        public static int Count(int bar) => Pool(bar).Length;
        public static ForgeCard Get(int bar, int id) => Pool(bar)[id];
        public static int[] Empty() => new[] { -1, -1, -1, -1, -1, -1, -1, -1, -1 };

        public static bool Valid(int[] slots)
        {
            if (slots == null || slots.Length != Start(Weapon) + Limit(Weapon)) return false;
            for (int bar = 0; bar <= Weapon; bar++)
            {
                int start = Start(bar);
                for (int i = 0; i < Limit(bar); i++)
                {
                    int id = slots[start + i];
                    if (id < -1 || id >= Count(bar)) return false;
                    if (id >= 0 && Array.IndexOf(slots, id, start, i) >= 0) return false;
                }
            }
            return true;
        }
    }
}
