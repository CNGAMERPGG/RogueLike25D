using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        static readonly string[] traitTitles = { "攻击专属", "主动专属", "闪避专属", "武器词条" };
        static readonly string[] traitHelp = {
            "跟随普通攻击出招，强化连击和收招。",
            "跟随主动技施放，影响起手与自定义动作。",
            "跟随闪避，强化路径、落点与反击。",
            "装备后，跟随武器攻击生效。"
        };
        Color PoolTint(int bar) => bar == 0 ? mint : bar == 1 ? violet :
            bar == 2 ? new Color(.49f, .82f, 1) : gold;
        internal Rect TraitCell(int bar, int slot)
        {
            if (draft.ViewingPerks || draft.Page != bar || !draft.HasTraits(bar)) return HiddenCell;
            return bar == WeaveTraits.Weapon
                ? new Rect(BoardX + 24 + slot * 394, BoardY + 202, 384, 104)
                : new Rect(BoardX + 806 + 199 * slot, BoardY + 144, 191, 47);
        }
        internal Rect TraitOption(int id)
        {
            int bar = draft.TraitBar;
            if (bar < 0 || draft.ViewingPerks || !draft.SpareTrait(bar, id)) return HiddenCell;
            int at = 0;
            for (int i = 0; i < id; i++) if (draft.SpareTrait(bar, i)) at++;
            // Three rows accommodate all 21 weapon traits, including starter gifts.
            int columns = bar == WeaveTraits.Weapon ? 7 : 6;
            float step = 1182f / columns;
            return new Rect(BoardX + 24 + (at % columns) * step, BoardY + 380 + (at / columns) * 59, step - 10, 51);
        }

        Token TraitAtPoint(Vector2 point)
        {
            int bar = draft.Page;
            for (int slot = 0; slot < WeaveTraits.Limit(bar); slot++)
                if (TraitCell(bar, slot).Contains(point)) return new Token(Part.Socket, bar, slot);
            if (draft.PickingTraits)
                for (int id = 0; id < WeaveTraits.Count(bar); id++)
                    if (TraitOption(id).Contains(point)) return new Token(Part.Trait, bar, id);
            return default;
        }

        void DropTrait(Token src, Token dest)
        {
            if (dest.Kind == Part.Outside) return;
            if (dest.Kind != Part.Socket || src.Bar != dest.Bar)
            {
                draft.Warning = "只能放入「" + traitTitles[src.Bar] + "」槽。";
                return;
            }
            int id = src.Kind == Part.Socket ? draft.TraitAt(src.Bar, src.Id) : src.Id;
            if (id >= 0) draft.EquipTrait(src.Bar, dest.Id, id);
        }

        void TraitRow(int bar)
        {
            bool weapon = bar == WeaveTraits.Weapon;
            Color color = PoolTint(bar);
            if (weapon)
            {
                var blade = Self.Forge.Card(0);
                Text(blade.Name, BoardX + 25, BoardY + 139, 215, 56, 24, SlotColor(draft.Loom?.WeaponGrade ?? 0), true);
                Text(blade.Text, BoardX + 248, BoardY + 139, 938, 56, 17, muted, true);
            }
            if (!draft.HasTraits(bar)) return;
            if (!weapon)
            {
                bool extra = draft.Loom?.IsJourney == true && draft.Loom.OwnedCount(bar) > WeaveTraits.Limit(bar);
                Text(extra ? "替换词条" : "专属词条", BoardX + 692, BoardY + 144, 106, 47, 18, extra ? gold : color);
            }
            for (int j = 0; j < WeaveTraits.Limit(bar); j++)
            {
                Rect cell = TraitCell(bar, j);
                int equipped = draft.TraitAt(bar, j);
                bool active = draft.TraitBar == bar && j == draft.TraitSlot;
                bool hot = cell.Contains(pointer);
                string name = equipped >= 0 ? WeaveTraits.Get(bar, equipped).Name :
                    draft.FreeTraitSlot(bar) >= 0 ? "＋ 装配" : "空槽";
                var itemTint = equipped < 0 ? muted : SlotColor(WeaveLoom.TraitGrade(bar, equipped));
                if (weapon)
                {
                    int grade = draft.Loom?.Grade(bar, j) ?? 0;
                    WeaveSlotFrame(cell, grade, active, hot);
                    Text("词条槽  " + (j + 1), cell.x, cell.y + 14, cell.width, 33, 17, SlotColor(grade));
                    if (equipped >= 0)
                        Box(cell.center.x - name.Length * 11 - 16, cell.y + 57, 6, 26, itemTint);
                    Text(name, cell.x, cell.y + 47, cell.width, 46, 22, itemTint);
                }
                else
                {
                    // Input-specific sockets have no grade restriction.
                    Box(cell.x, cell.y, cell.width, cell.height, active || hot ? color : teal);
                    Box(cell.x + 2, cell.y + 2, cell.width - 4, cell.height - 4, hot || active ? teal : ink);
                    Text((j + 1).ToString(), cell.x, cell.y, 42, cell.height, 17, color);
                    if (equipped >= 0) Box(cell.x + 40, cell.y + 11, 5, 25, itemTint);
                    Text(name, cell.x + 48, cell.y, cell.width - 58, cell.height, 18, itemTint);
                }
            }
        }

        bool IsNewPerk(WeaveLoom loom, LoomPerk perk) => loom.Rank(perk) > (saved.Loom?.Rank(perk) ?? 0);

        bool HasNewPerks(WeaveLoom loom)
        {
            if (loom == null || loom == saved.Loom) return false;
            for (int i = 0; i < LoomCards.Count; i++)
                if (IsNewPerk(loom, (LoomPerk)i)) return true;
            return false;
        }

        void PerkButton()
        {
            var loom = draft.Loom;
            if (loom == null) return;
            for (int i = 0; i < LoomCards.Count; i++)
            {
                if (!loom.Has((LoomPerk)i)) continue;
                bool fresh = HasNewPerks(loom);
                Button(draft.ViewingPerks ? "返回编织" : fresh ? "本局强化  · 新" : "本局强化",
                    BoardX + 711, BoardY + 12, 188, 43, () => draft.PerkPage = draft.ViewingPerks ? -1 : 0,
                    draft.ViewingPerks || fresh, 17);
                return;
            }
        }

        void PerkPanel()
        {
            var loom = draft.Loom;
            const int perPage = 12;
            int count = 0;
            for (int i = 0; i < LoomCards.Count; i++) if (loom.Has((LoomPerk)i)) count++;
            int pages = Mathf.Max(1, (count + perPage - 1) / perPage);
            float x = BoardX, y = BoardY;
            Text("本局强化   /   " + count, x + 30, y + 151, 230, 53, 23, gold, true);
            Text("每组上限 " + draft.Depth + " 招    /    " + bindings[0] + (loom.Reverse ? "逆序" : "正序") +
                (draft.DoubleMod ? "    /    双重修饰" : ""), x + 273, y + 151, 587, 53, 18, mint, true);
            if (pages > 1)
            {
                Button("‹", x + 996, y + 155, 52, 44, draft.PerkPage > 0 ? (Action)(() => draft.PerkPage--) : null);
                Text((draft.PerkPage + 1) + " / " + pages, x + 1049, y + 155, 88, 44, 17, ivory);
                Button("›", x + 1138, y + 155, 52, 44, draft.PerkPage + 1 < pages ? (Action)(() => draft.PerkPage++) : null);
            }

            int shown = -draft.PerkPage * perPage;
            int inspect = -1;
            // Keep newly acquired cards at the front until the board is applied.
            for (int section = 0; section < 2; section++)
            {
                for (int i = 0; i < LoomCards.Count && shown < perPage; i++)
                {
                    var perk = (LoomPerk)i;
                    bool fresh = IsNewPerk(loom, perk);
                    if (!loom.Has(perk) || (section == 0) != fresh) continue;
                    int at = shown++;
                    if (at < 0) continue;
                    Rect r = new Rect(x + 24 + (at % 3) * 394, y + 221 + (at / 3) * 73, 384, 64);
                    PadTarget(r);
                    Color tint = SlotColor(LoomCards.Grade(perk));
                    bool hot = r.Contains(pointer);
                    Box(r.x, r.y, r.width, r.height, hot ? teal : ink);
                    Box(r.x, r.y, 5, r.height, tint);
                    if (fresh) Text("新", r.x + 7, r.y, 34, r.height, 15, gold);
                    Text(LoomCards.Title(perk), r.x + 43, r.y, 249, r.height, 20, tint, true);
                    Text("× " + loom.Rank(perk), r.x + 303, r.y, 66, r.height, 18, ivory);
                    if (hot || inspect < 0) inspect = i;
                }
            }
            if (inspect >= 0)
            {
                var item = (LoomPerk)inspect;
                Box(x + 24, y + 527, 1172, 89, ink);
                Text(LoomCards.Title(item), x + 42, y + 527, 201, 89, 21, SlotColor(LoomCards.Grade(item)), true);
                Text(LoomCards.Description(item), x + 244, y + 527, 932, 89, 19, ivory, true);
            }
        }

        void TraitPicker(Token hover)
        {
            int pool = draft.TraitBar, slot = draft.TraitSlot;
            if (!draft.HasTraits(pool)) return;
            var color = PoolTint(pool);
            int selected = draft.TraitAt(pool, slot);
            float x = BoardX, y = BoardY;
            Text(traitTitles[pool] + "   /   槽 " + (slot + 1), x + 28, y + 315, 229, 53, 22, color, true);
            int at = WeaveTraits.Start(pool), size = WeaveTraits.Limit(pool);
            bool extra = draft.Loom?.IsJourney == true && draft.Loom.OwnedCount(pool) > size;
            string guide = extra ? "先选上方槽位，再选备用词条替换。卸下的词条会保留。" : traitHelp[pool];
            Text(guide, x + 262, y + 315, 488, 53, 17, extra ? gold : muted, true);
            if (draft.FreeTraitSlot(pool) >= 0)
                Button("补齐本栏", x + 761, y + 319, 137, 44, () => draft.FillEmpty(pool), false, 17);
            if (selected >= 0)
                Button("卸下", x + 908, y + 319, 109, 44, () => draft.EquipTrait(pool, slot, -1), false, 17);
            if (pool != WeaveTraits.Weapon)
                Button("返回动作", x + 1027, y + 319, 168, 44, draft.CloseTraits, false, 17);
            bool equipped = false;
            for (int i = at; i < at + size; i++) if (draft.Traits[i] >= 0) equipped = true;
            if (equipped)
                Button("清空本栏", x + 1032, y + 12, 163, 43, draft.ClearTraits, false, 17);
            bool hasOptions = false;
            for (int i = 0; i < WeaveTraits.Count(pool); i++)
            {
                Rect r = TraitOption(i);
                if (r.width <= 0) continue;
                hasOptions = true;
                var option = WeaveTraits.Get(pool, i);
                int used = Array.IndexOf(draft.Traits, i, at, size);
                bool current = i == selected, hot = r.Contains(pointer);
                Box(r.x, r.y, r.width, r.height, current || used >= 0 ? color : hot ? ivory : teal);
                Box(r.x + 2, r.y + 2, r.width - 4, r.height - 4, current || hot || used >= 0 ? teal : ink);
                int grade = WeaveLoom.TraitGrade(pool, i);
                PaletteMark(r, grade, saved.Loom?.AllowsTrait(pool, i) == false);
                if (used >= 0)
                    Text((used - at + 1).ToString(), r.x + 10, r.y, 23, r.height, 16, color);
                else if (extra)
                    Text("备", r.x + 10, r.y, 23, r.height, 16, gold);
                if (draft.Loom?.IsJourney == true) StockBadge(r, 1);
                Text(option.Name, r.x + 33, r.y + 4, r.width - 61, r.height - 6, option.Name.Length > 5 ? 16 : 18, SlotColor(grade));
            }
            if (!hasOptions)
                Text("本栏词条已全部装配。卸下后可重新选择。", x + 24, y + 412, 1172, 68, 19, muted);
            int inspect = hover.Kind == Part.Trait ? hover.Id : selected;
            if (hover.Kind == Part.Socket) inspect = draft.TraitAt(hover.Bar, hover.Id);
            var detail = inspect < 0 ? null : WeaveTraits.Get(pool, inspect);
            Box(x + 24, y + 564, 1172, 71, ink);
            var detailTint = inspect < 0 ? color : SlotColor(WeaveLoom.TraitGrade(pool, inspect));
            Text(detail == null ? traitTitles[pool] : detail.Name, x + 38, y + 564, 163, 71, 20, detailTint, true);
            string description = detail?.Text ?? (padMode ? "按 A 装入当前槽，或按 X 拿起词条。" : "点击装入当前槽，或拖动到指定槽位。");
            if (draft.Warning != null) description = hover.Kind == Part.Trait ? draft.Warning + "   " + description : draft.Warning;
            Text(description,
                x + 213, y + 564, 954, 71, 18, draft.Warning != null ? gold : ivory, true);
        }
    }
}
