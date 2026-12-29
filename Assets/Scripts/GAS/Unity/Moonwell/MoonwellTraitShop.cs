using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        internal bool shopOpen;
        bool shopVisited;
        int shopBar, shopPage, lastBought;
        const int OffersPerPage = 4, ShopTabs = WeaveLoom.ModShelf + 1;
        bool Components => shopBar >= WeaveLoom.MoveShelf;
        int ShelfSize => shopBar == WeaveLoom.MoveShelf ? WeavePlan.Moves.Length :
            shopBar == WeaveLoom.ModShelf ? WeavePlan.Mods.Length : WeaveTraits.Count(shopBar);

        // Pixel art at the same logical scale as the other HUD emblems.
        static readonly string[] purse = {
            "..o.+.o..",
            "..+++++..",
            "...ooo...",
            "..=====..",
            "...+++...",
            "..#++++..",
            ".#++++++.",
            ".+++=+++o",
            "o++===++o",
            "o+++=+++o",
            ".ooooooo."
        };
        void GoldPurse(float x, float y)
        {
            if (layoutOnly) return;
            var shade = new Color(.85f, .48f, .14f);
            for (int row = 0; row < purse.Length; row++)
            {
                string line = purse[row];
                for (int col = 0; col < line.Length;)
                {
                    int start = col;
                    char c = line[col++];
                    while (col < line.Length && line[col] == c) col++;
                    if (c != '.') Box(x + 3 * start, y + 3 * row, 3 * (col - start), 3,
                        c == '+' ? gold : c == 'o' ? shade : c == '#' ? ivory : ink);
                }
            }
        }

        void ShopButton(float x, float y)
        {
            if (remote || Self?.Forge?.Loom?.IsJourney != true) return;
            bool hot = Button("", x, y, 200, 43, () => OpenTraitShop(rulesOpen ? draft.Page : 0));
            if (hot || !shopVisited)
            {
                Box(x, y, 200, 43, gold);
                Box(x + 2, y + 2, 196, 39, hot ? teal : new Color(.18f, .14f, .08f));
            }
            GoldPurse(x + 11, y + 5);
            Text("商店", x + 44, y, 57, 43, 21, ivory);
            Text(Self.Gold + " 金", x + 101, y, 91, 43, 18, gold);
        }

        internal void OpenTraitShop(int bar)
        {
            if (remote || Self?.Forge?.Loom?.IsJourney != true || (uint)bar >= ShopTabs) return;
            shopVisited = true;
            shopOpen = true;
            shopBar = bar;
            if (padMode) FocusPad(BuyArea(0));
            shopPage = 0;
            lastBought = -1;
            buttons.Clear();
        }

        internal void CloseTraitShop()
        {
            shopOpen = false;
            buttons.Clear();
        }

        // Keep purchased cards in place so a fast second click can never buy a different item.
        bool Listed(int id) => Components ? Self.Forge.Loom.ListsComponent(shopBar, id) :
            Self.Forge.Loom.OnSale(shopBar, id) &&
            !(shopBar == 3 && id == WeaveLoom.WeaponTrait(Self.Forge.Family));

        bool IsEquipped(int id)
        {
            var slots = rulesOpen ? draft.Traits : Self.Forge.Traits;
            return Array.IndexOf(slots, id, WeaveTraits.Start(shopBar), WeaveTraits.Limit(shopBar)) >= 0;
        }

        internal Rect BuyArea(int index) => new Rect((w - 1120) / 2 + 388 + index % 2 * 544,
            (h - 680) / 2 + 302 + index / 2 * 212, 146, 42);

        internal bool BuyOffer(int id)
        {
            if (!shopOpen || !Listed(id) || !menu.PurchaseTrait(shopBar, id)) return false;
            lastBought = id;
            return true;
        }

        string ComponentName(int id)
        {
            if (shopBar == WeaveLoom.ModShelf) return WeavePlan.Mods[id];
            switch ((WeaveMove)id)
            {
                case WeaveMove.Native: return MoveName(Self.Forge, 2, WeaveMove.Native);
                case WeaveMove.Parry: return "格挡";
                default: return WeavePlan.Moves[id];
            }
        }

        void ShopItemHeader(float x, float y, int id, int grade, WeaveMove icon, string name)
        {
            var tint = SlotColor(grade);
            Panel(x, y, 528, 202, id == lastBought ? mint : teal);
            PaletteMark(new Rect(x, y, 528, 202), grade, false);
            Emblem(icon, x + 21, y + 23, 3, tint);
            Text(name, x + 65, y + 10, Components ? 238 : 394, 48, 24, tint, true);
        }

        void ComponentCard(int id, int index)
        {
            var loom = Self.Forge.Loom;
            var area = BuyArea(index);
            float x = area.x - 364, y = area.y - 144;
            bool mod = shopBar == WeaveLoom.ModShelf;
            int grade = mod ? WeaveLoom.ModGrade((WeaveMod)id) : WeaveLoom.MoveGrade((WeaveMove)id);
            var move = (WeaveMove)id;
            int owned = mod ? loom.OwnedMod((WeaveMod)id) : loom.OwnedMove(move);
            int remaining = !rulesOpen ? 0 : mod ? draft.Available((WeaveMod)id) : draft.Available(move);
            ShopItemHeader(x, y, id, grade, mod ? WeaveMove.Nova : move, ComponentName(id));
            string stock = (rulesOpen ? "可用 " + remaining + "  /  " : "") + "持有 " + owned;
            Text(stock, x + 304, y + 12, 207, 44, 18, mint);
            string detail = mod ? WeavePlan.ModDetails[id] :
                move == WeaveMove.Refresh ? WeavePlan.Details[id] : MoveHelp(1, move);
            Text(detail, x + 22, y + 60, 482, 78, 19, muted, true);
            int price = loom.TraitPrice(shopBar, id);
            bool full = !loom.OnSale(shopBar, id);
            bool canBuy = !full && Self.Gold >= price;
            Text(price + " 金  /  份", x + 22, y + 144, 200, 42, 20, gold, true);
            Button(full ? "已达上限" : canBuy ? "购买  +1" : "金币不足", area.x, area.y, area.width, area.height,
                canBuy ? (Action)(() => BuyOffer(id)) : null, canBuy);
            if (!canBuy) PadTarget(area);
        }

        void ShopCard(int id, int index)
        {
            if (Components) { ComponentCard(id, index); return; }
            var loom = Self.Forge.Loom;
            var item = WeaveTraits.Get(shopBar, id);
            var area = BuyArea(index);
            float x = area.x - 364, y = area.y - 144;
            bool owned = loom.AllowsTrait(shopBar, id);
            int price = loom.TraitPrice(shopBar, id);
            int grade = WeaveLoom.TraitGrade(shopBar, id);
            bool fits = shopBar != WeaveTraits.Weapon;
            for (int i = 0; !fits && i < WeaveTraits.Limit(shopBar); ++i)
                fits = loom.Grade(shopBar, i) >= grade;
            bool affordable = fits && Self.Gold >= price;
            ShopItemHeader(x, y, id, grade, tabIcons[shopBar], item.Name);
            Text(item.Text, x + 22, y + 60, 482, 78, 19, muted, true);
            if (owned || !affordable) PadTarget(area);
            if (owned)
                Text(IsEquipped(id) ? "已装配" : "已收纳", x + 22, y + 144, 485, 42, 19, mint, true);
            else
            {
                Text(price + " 金", x + 22, y + 144, 170, 42, 22, gold, true);
                Button(!fits ? "需提升槽位" : affordable ? "购买" : "金币不足", area.x, area.y, area.width, area.height,
                    affordable ? (Action)(() => BuyOffer(id)) : null, affordable);
            }
        }

        void DrawTraitShop()
        {
            if (!layoutOnly) GUI.DrawTexture(new Rect(0, 0, w, h), room, ScaleMode.ScaleAndCrop);
            Box(0, 0, w, h, Fade(ink, .82f));
            float x = (w - 1120) / 2, y = (h - 680) / 2;
            Panel(x, y, 1120, 680, teal);
            Text("词 条 商 店", x + 25, y + 6, 240, 68, 30, ivory, true);
            GoldPurse(x + 692, y + 21);
            Text(Self.Gold + " 金", x + 719, y + 8, 132, 61, 22, gold);
            if (padMode) Text("LB / RB 切栏    A 购买", x + 261, y + 8, 348, 61, 19, muted);
            Button((rulesOpen ? "返回编织" : "返回集市") + (padMode ? "   B" : "   Esc"), x + 873, y + 16, 223, 46, CloseTraitShop);
            for (int bar = 0; bar < ShopTabs; bar++)
            {
                int dest = bar;
                string title = bar < 4 ? weaveTabs[bar] : bar == WeaveLoom.MoveShelf ? "动作补充" : "修饰补充";
                Button(title, x + 24 + bar * 180, y + 82, 172, 53, () => OpenTraitShop(dest), bar == shopBar, 19);
            }
            int count = 0;
            for (int id = 0; id < ShelfSize; id++)
            {
                if (!Listed(id)) continue;
                if (count / OffersPerPage == shopPage) ShopCard(id, count % OffersPerPage);
                ++count;
            }
            int pages = (count + OffersPerPage - 1) / OffersPerPage;
            if (pages > 1)
            {
                Button("上一页", x + 820, y + 603, 96, 45, shopPage > 0 ? (Action)(() => --shopPage) : null, false, 18);
                Text((shopPage + 1) + " / " + pages, x + 916, y + 603, 84, 45, 18, muted);
                Button("下一页", x + 1000, y + 603, 96, 45, shopPage + 1 < pages ? (Action)(() => ++shopPage) : null, false, 18);
            }
            string tip = "专属词条有空位会自动装配。取消编织不会退回金币。";
            if (Components)
            {
                tip = lastBought < 0 ? "三栏共用库存。装配占一份，拆下返还。武器攻击不限量。" :
                    ComponentName(lastBought) + "  +1    已入库，可在编织中装配。";
            }
            else if (lastBought >= 0)
            {
                string name = WeaveTraits.Get(shopBar, lastBought).Name;
                bool full = Self.Forge.Loom.OwnedCount(shopBar) > WeaveTraits.Limit(shopBar);
                if (IsEquipped(lastBought)) tip = name + "  已自动装配";
                else if (!full) tip = name + "  已收纳，提升武器格品质后可装配。";
                else
                {
                    tip = name + (rulesOpen ? "  已收纳，可替换已有词条。" : "  已收纳，下一关可在编织中更换。");
                    if (rulesOpen) Button("去更换", x + 606, y + 603, 162, 45, () =>
                    {
                        CloseTraitShop();
                        draft.FocusTrait(shopBar, 0);
                    }, true);
                }
            }
            Text(tip, x + 25, y + 591, 575, 68, 18, lastBought < 0 ? muted : mint, true);
        }
    }
}
