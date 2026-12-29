using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        internal bool shopOpen;
        int shopBar, shopPage, lastBought;
        const int OffersPerPage = 4;

        void ShopButton(float x, float y)
        {
            if (remote || Self?.Forge?.Loom?.IsJourney != true) return;
            Button("词条商店    " + Self.Gold + " 金", x, y, 200, 43,
                () => OpenTraitShop(rulesOpen ? draft.Page : 0), false, 19);
        }

        internal void OpenTraitShop(int bar)
        {
            if (remote || Self?.Forge?.Loom?.IsJourney != true || (uint)bar > 3) return;
            shopOpen = true;
            shopBar = bar;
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
        bool Listed(int id) => Self.Forge.Loom.OnSale(shopBar, id) &&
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

        void ShopCard(int id, int index)
        {
            var loom = Self.Forge.Loom;
            var item = WeaveTraits.Get(shopBar, id);
            var area = BuyArea(index);
            float x = area.x - 364, y = area.y - 144;
            bool owned = loom.AllowsTrait(shopBar, id);
            int price = loom.TraitPrice(shopBar, id);
            bool fits = shopBar != WeaveTraits.Weapon;
            for (int i = 0; !fits && i < WeaveTraits.Limit(shopBar); ++i)
                fits = loom.Grade(shopBar, i) >= WeaveLoom.TraitGrade(shopBar, id);
            bool affordable = fits && Self.Gold >= price;
            var tint = SlotColor(WeaveLoom.TraitGrade(shopBar, id));
            Panel(x, y, 528, 202, id == lastBought ? mint : teal);
            Box(x + 2, y + 2, 524, 4, tint);
            Emblem(tabIcons[shopBar], x + 21, y + 23, 3, tint);
            Text(item.Name, x + 65, y + 10, 394, 48, 24, ivory, true);
            Text(item.Text, x + 22, y + 60, 482, 78, 19, muted, true);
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
            GUI.DrawTexture(new Rect(0, 0, w, h), room, ScaleMode.ScaleAndCrop);
            Box(0, 0, w, h, Fade(ink, .82f));
            float x = (w - 1120) / 2, y = (h - 680) / 2;
            Panel(x, y, 1120, 680, teal);
            Text("词 条 商 店", x + 25, y + 6, 240, 68, 30, ivory, true);
            Text("钱袋    " + Self.Gold + " 金", x + 652, y + 8, 199, 61, 22, gold);
            Button(rulesOpen ? "返回编织   Esc" : "返回集市   Esc", x + 873, y + 16, 223, 46, CloseTraitShop);
            for (int bar = 0; bar < 4; bar++)
            {
                int dest = bar;
                Button(weaveTabs[bar], x + 24 + bar * 270, y + 82, 262, 53, () => OpenTraitShop(dest), bar == shopBar);
            }
            int count = 0;
            for (int id = 0; id < WeaveTraits.Count(shopBar); id++)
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
            string tip = "购买立即扣款，有空位时自动装配。取消编织不会退回金币。";
            if (lastBought >= 0)
            {
                string name = WeaveTraits.Get(shopBar, lastBought).Name;
                bool full = Self.Forge.Loom.OwnedCount(shopBar) > WeaveTraits.Limit(shopBar);
                if (IsEquipped(lastBought)) tip = name + "  已自动装配";
                else if (!full) tip = name + "  已收纳，提升武器格品质后可装配。";
                else
                {
                    tip = name + (rulesOpen ? "  已收纳，可替换已有词条。" : "  已收纳，下一关按 B 可更换。");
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
