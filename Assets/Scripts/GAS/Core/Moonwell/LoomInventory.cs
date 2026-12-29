using System;

namespace RogueLike25D.Moonwell
{
    public sealed partial class WeaveLoom
    {
        public const int MoveShelf = 4, ModShelf = 5;
        static readonly int[] movePrices = { 20, 35, 50, 70, 90 };
        static readonly int[] modPrices = { 15, 25, 40, 55, 75 };

        // A stage or perk grants the first copy by unlocking the component. Only
        // extra copies need storage, independent of the currently equipped weapon.
        byte[] extraMoves = new byte[moves.Length], extraMods = new byte[mods.Length];

        public int OwnedMove(WeaveMove move) => !Allows(move) ? 0 :
            !IsJourney || move == WeaveMove.Weapon ? int.MaxValue :
            (move == WeaveMove.Refresh ? 2 : 1) + extraMoves[(int)move];

        public int OwnedMod(WeaveMod mod) => !Allows(mod) ? 0 :
            !IsJourney || mod == WeaveMod.None ? int.MaxValue : 1 + extraMods[(int)mod];

        public static int UsedMove(WeaveCard[][] bars, WeaveMove move)
        {
            int count = 0;
            foreach (var bar in bars)
                foreach (var card in bar)
                    if (card.Move == move) count++;
            return count;
        }

        public static int UsedMod(WeaveCard[][] bars, WeaveMod mod)
        {
            if (mod == WeaveMod.None) return 0;
            int count = 0;
            foreach (var bar in bars)
                foreach (var card in bar)
                {
                    if (card.Mod == mod) count++;
                    if (card.Extra == mod) count++;
                }
            return count;
        }

        // Check the post-edit snapshot together. Swaps, undo and moving a card
        // across bars do not spend or refund items. Links are conditions, not stock.
        public string StockError(WeaveCard[][] bars)
        {
            if (!IsJourney) return null;
            if (bars == null || bars.Length != 3) return "需要同时提交三栏编织。";
            Span<byte> usedMoves = stackalloc byte[moves.Length];
            Span<byte> usedMods = stackalloc byte[mods.Length];
            usedMoves.Clear();
            usedMods.Clear();
            foreach (var bar in bars)
            {
                if (bar == null || bar.Length > WeavePlan.Capacity) return "无效的编织栏。";
                foreach (var c in bar)
                {
                    if ((uint)c.Move >= moves.Length || (uint)c.Mod >= mods.Length || (uint)c.Extra >= mods.Length)
                        return "无效的编织组件。";
                    usedMoves[(int)c.Move]++;
                    usedMods[(int)c.Mod]++;
                    usedMods[(int)c.Extra]++;
                }
            }
            for (int i = 1; i < usedMoves.Length; i++)
            {
                if (usedMoves[i] == 0) continue;
                int owned = OwnedMove((WeaveMove)i);
                if (usedMoves[i] > owned)
                    return $"「{WeavePlan.Moves[i]}」三栏共需 {usedMoves[i]} 份，已有 {owned} 份。请先卸下或到商店补充。";
            }
            for (int i = 1; i < usedMods.Length; i++)
            {
                if (usedMods[i] == 0) continue;
                int owned = OwnedMod((WeaveMod)i);
                if (usedMods[i] > owned)
                    return $"「{WeavePlan.Mods[i]}」三栏共需 {usedMods[i]} 份，已有 {owned} 份。请先卸下或到商店补充。";
            }
            return null;
        }

        // Keep the shelf order stable when an item sells out.
        public bool ListsComponent(int bar, int id) => IsJourney && id > 0 &&
            (bar == MoveShelf && Allows((WeaveMove)id) || bar == ModShelf && Allows((WeaveMod)id));

        int MoveLimit(WeaveMove move)
        {
            if (move == WeaveMove.Refresh)
            {
                // One refund must immediately follow one eligible defence.
                int parries = Size(1) / 2 + (AllowsMove(0, WeaveMove.Parry) ? Size(0) / 2 : 0);
                return Math.Min(parries, OwnedMove(WeaveMove.Parry)) +
                    Math.Min(Size(2) / 2, OwnedMove(WeaveMove.Native));
            }
            int slots = 0;
            for (int bar = 0; bar < 3; bar++)
                if (AllowsMove(bar, move)) slots += Size(bar);
            return slots;
        }

        bool CanAddCopy(int bar, int id) => ListsComponent(bar, id) &&
            (bar == MoveShelf ? OwnedMove((WeaveMove)id) < MoveLimit((WeaveMove)id) :
            // Double modifiers still require two DIFFERENT types per socket.
            OwnedMod((WeaveMod)id) < Size(0) + Size(1) + Size(2));

        void AddCopy(int bar, int id)
        {
            if (bar == MoveShelf) extraMoves[id]++;
            else extraMods[id]++;
        }

        // A duplication reward includes the pieces it copies. It must not consume
        // a spare purchased for another bar, or silently overdraw the inventory.
        void GrantDuplicate(WeaveCard card)
        {
            if (CanAddCopy(MoveShelf, (int)card.Move)) AddCopy(MoveShelf, (int)card.Move);
            if (CanAddCopy(ModShelf, (int)card.Mod)) AddCopy(ModShelf, (int)card.Mod);
            if (CanAddCopy(ModShelf, (int)card.Extra)) AddCopy(ModShelf, (int)card.Extra);
        }
    }
}
