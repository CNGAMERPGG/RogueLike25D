using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        static readonly string[] traitTitles = { "左键专属", "右键专属", "闪避专属", "武器词条" };
        static readonly string[] traitHelp = {
            "跟随左键出招，强化连击和收招。",
            "跟随右键施放，影响主动技与自定义动作。",
            "跟随空格闪避，强化路径、落点与反击。",
            "下方彩条标明所需品质，词条只能装进同级或更高的格子。"
        };
        Color PoolTint(int bar) => bar == 0 ? mint : bar == 1 ? violet :
            bar == 2 ? new Color(.49f, .82f, 1) : gold;
        internal Rect TraitCell(int bar, int slot)
        {
            if (bar == WeaveTraits.Weapon)
                return new Rect(BoardX + 198 + slot * 246, BoardY + 346, 237, 45);
            int row = Array.IndexOf(draft.Order, bar);
            return new Rect(BoardX + 1080 + 126 * slot, BoardY + 60 + 95 * row, 120, 88);
        }
        internal Rect TraitOption(int id) => new Rect(BoardX + 25 + (id % 8) * 164,
            BoardY + 460 + (id / 8) * 68, 155, 60);

        Token TraitAtPoint(Vector2 point)
        {
            for (int bar = 0; bar <= WeaveTraits.Weapon; bar++)
                for (int slot = 0; slot < WeaveTraits.Limit(bar); slot++)
                    if (TraitCell(bar, slot).Contains(point)) return new Token(Part.Socket, bar, slot);
            if (draft.PickingTraits)
                for (int id = 0; id < WeaveTraits.Count(draft.TraitBar); id++)
                    if (TraitOption(id).Contains(point)) return new Token(Part.Trait, draft.TraitBar, id);
            return default;
        }

        void DropTrait(Token src, Token dest)
        {
            if (dest.Kind == Part.Outside) return;
            if (dest.Kind != Part.Socket || src.Bar != dest.Bar)
            {
                draft.Warning = "只能放入「" + traitTitles[src.Bar] + "」槽。拖动行头可以调整整栏的显示位置。";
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
                var top = BoardY + 346;
                Button("武器  ·  " + Self.Forge.Card(0).Name, BoardX + 24, top, 166, 45,
                    () => draft.FocusTrait(WeaveTraits.Weapon, 0), draft.TraitBar == bar, 17);
                if (draft.Loom != null)
                {
                    bool fresh = HasNewPerks(draft.Loom);
                    Button(draft.ViewingPerks ? "返回编织" : fresh ? "本局强化  · 新" : "本局强化", BoardX + 943, top, 157, 45,
                        () =>
                        {
                            bool close = draft.ViewingPerks;
                            draft.CloseTraits();
                            if (!close) draft.PerkPage = 0;
                        }, draft.ViewingPerks || fresh, 17);
                }
                Button(draft.HasEmpty ? "一键补齐所有空槽" : "已装满 9 个槽", BoardX + 1109, top, 217, 45,
                    draft.HasEmpty ? (Action)draft.FillEmpty : null, false, 17);
            }
            for (int j = 0; j < WeaveTraits.Limit(bar); j++)
            {
                Rect cell = TraitCell(bar, j);
                int equipped = draft.TraitAt(bar, j);
                bool active = draft.TraitBar == bar && j == draft.TraitSlot;
                bool hot = cell.Contains(pointer);
                string name = equipped < 0 ? "＋ 装配" : WeaveTraits.Get(bar, equipped).Name;
                Box(cell.x, cell.y, cell.width, cell.height, hot || active ? color : equipped >= 0 ? Fade(color, .6f) : teal);
                Box(cell.x + 2, cell.y + 2, cell.width - 4, cell.height - 4, hot || active ? teal : ink);
                if (weapon)
                {
                    int grade = draft.Loom?.Grade(bar, j) ?? 0;
                    var tint = SlotColor(grade);
                    Box(cell.x + 2, cell.y + 2, 5, cell.height - 4, tint);
                    Text(WeaveLoom.GradeName(grade), cell.x + 10, cell.y, 56, cell.height, 16, tint);
                    Text(name, cell.x + 66, cell.y, 165, cell.height, 18, equipped < 0 ? muted : ivory);
                }
                else
                {
                    Text("◇ 专属 " + (j + 1), cell.x, cell.y + 7, cell.width, 27, 15, color);
                    Text(name, cell.x, cell.y + 34, cell.width, 44, 18, equipped < 0 ? muted : ivory);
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

        void PerkPanel()
        {
            var loom = draft.Loom;
            const int perPage = 12;
            int count = 0;
            for (int i = 0; i < LoomCards.Count; i++) if (loom.Has((LoomPerk)i)) count++;
            int pages = Mathf.Max(1, (count + perPage - 1) / perPage);
            float x = BoardX, y = BoardY;
            Text("本局强化  /  " + count, x + 30, y + 397, 216, 53, 21, gold, true);
            Text("每组上限 " + draft.Depth + " 招    /    " + (loom.Reverse ? "左键逆序" : "左键正序") +
                "    /    " + (draft.DoubleMod ? "双重修饰" : "单修饰"), x + 265, y + 397, 587, 53, 18, mint, true);
            Button("‹", x + 878, y + 401, 52, 44, draft.PerkPage > 0 ? (Action)(() => draft.PerkPage--) : null);
            Text((draft.PerkPage + 1) + " / " + pages, x + 931, y + 401, 88, 44, 17, ivory);
            Button("›", x + 1021, y + 401, 52, 44, draft.PerkPage + 1 < pages ? (Action)(() => draft.PerkPage++) : null);
            Button("返回编织", x + 1110, y + 401, 216, 44, draft.CloseTraits, false, 18);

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
                    Rect r = new Rect(x + 25 + (at % 4) * 328, y + 454 + (at / 4) * 57, 318, 50);
                    Color tint = SlotColor(LoomCards.Grade(perk));
                    bool hot = r.Contains(pointer);
                    Box(r.x, r.y, r.width, r.height, hot ? teal : ink);
                    Box(r.x, r.y, 5, r.height, tint);
                    if (fresh) Text("新", r.x + 7, r.y, 34, r.height, 15, gold);
                    Text(LoomCards.Title(perk), r.x + 43, r.y, 205, r.height, 18, tint, true);
                    Text("× " + loom.Rank(perk), r.x + 250, r.y, 66, r.height, 16, ivory);
                    if (hot || inspect < 0) inspect = i;
                }
            }
            if (count == 0)
                Text("通关后可选择锻造、获取新组件或改变编织规则。", x + 30, y + 479, 1290, 84, 21, muted);
            if (inspect >= 0)
            {
                var item = (LoomPerk)inspect;
                Text(LoomCards.Title(item), x + 32, y + 629, 201, 45, 19, SlotColor(LoomCards.Grade(item)), true);
                Text(LoomCards.Description(item), x + 238, y + 622, 1086, 52, 17, ivory, true);
            }
            Text("选中动作格返回编织。新解锁的组件在对应栏中有金色标记。", x + 28, y + 685, 880, 45, 17, mint, true);
        }

        void TraitPicker(Token hover)
        {
            int pool = draft.TraitBar, slot = draft.TraitSlot;
            var color = PoolTint(pool);
            int selected = draft.TraitAt(pool, slot);
            float x = BoardX, y = BoardY;
            Text(traitTitles[pool] + "   /   槽 " + (slot + 1), x + 28, y + 397, 268, 53, 22, color, true);
            Text(traitHelp[pool], x + 295, y + 397, 635, 53, 17, muted, true);
            Button("卸下", x + 954, y + 401, 146, 44,
                selected >= 0 ? (Action)(() => draft.EquipTrait(pool, slot, -1)) : null, false, 18);
            Button("返回动作    Esc", x + 1110, y + 401, 216, 44, draft.CloseTraits, false, 18);
            for (int i = 0; i < WeaveTraits.Count(pool); i++)
            {
                Rect r = TraitOption(i);
                var option = WeaveTraits.Get(pool, i);
                int used = Array.IndexOf(draft.Traits, i, WeaveTraits.Start(pool), WeaveTraits.Limit(pool));
                bool current = i == selected, hot = r.Contains(pointer);
                Box(r.x, r.y, r.width, r.height, current || used >= 0 ? color : hot ? ivory : teal);
                if (!current) Box(r.x + 2, r.y + 2, r.width - 4, r.height - 4, hot || used >= 0 ? teal : ink);
                Text(used < 0 ? (i + 1).ToString("00") : "◆" + (used - WeaveTraits.Start(pool) + 1),
                    r.x + 3, r.y, 40, r.height, 15, current ? ink : used < 0 ? muted : color);
                bool weapon = pool == WeaveTraits.Weapon && draft.Loom != null;
                int tier = weapon ? WeaveLoom.TraitGrade(pool, i) : 0;
                bool fits = !weapon || draft.Loom.Grade(pool, slot) >= tier;
                if (weapon) Box(r.x + 4, r.yMax - 6, r.width - 8, 4, SlotColor(tier));
                Text(option.Name, r.x + 41, r.y, r.width - 45, r.height, 18, current ? ink : fits ? ivory : muted);
            }
            int inspect = hover.Kind == Part.Trait ? hover.Id : selected;
            int group = pool;
            if (hover.Kind == Part.Socket && draft.TraitAt(hover.Bar, hover.Id) >= 0)
            {
                group = hover.Bar; inspect = draft.TraitAt(group, hover.Id);
            }
            var detail = inspect < 0 ? null : WeaveTraits.Get(group, inspect);
            Box(x + 25, y + 598, 1300, 57, ink);
            Text(detail == null ? traitTitles[pool] : detail.Name, x + 38, y + 598, 177, 57, 20, PoolTint(group), true);
            string info = detail?.Text ?? "悬停查看效果，点击装入当前槽，或拖动到对应的专属槽。";
            if (group == WeaveTraits.Weapon && inspect >= 0)
                info = "需要" + WeaveLoom.GradeName(WeaveLoom.TraitGrade(group, inspect)) + "格    " + info;
            Text(info, x + 203, y + 598, 1104, 57, 18, ivory, true);
            Text(draft.Warning ?? "点击装入并选中下一空槽    /    同栏拖动交换    /    词条不占动作格",
                x + 28, y + 672, 895, 44, 17, draft.Warning != null ? gold : mint, true);
            Text("每种限装一次    /    Ctrl + Z 撤销    /    B 应用", x + 28, y + 715, 868, 38, 16, muted, true);
        }
    }
}
