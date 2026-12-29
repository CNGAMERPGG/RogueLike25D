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
            "作用于当前武器的直接命中，换武器时保留。"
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
                Text("换武器保留", BoardX + 947, top, 153, 45, 17, gold);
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
                    Text("◇  " + (j + 1), cell.x + 6, cell.y, 59, cell.height, 16, gold);
                    Text(name, cell.x + 61, cell.y, 160, cell.height, 18, equipped < 0 ? muted : ivory);
                }
                else
                {
                    Text("◇ 专属 " + (j + 1), cell.x, cell.y + 7, cell.width, 27, 15, color);
                    Text(name, cell.x, cell.y + 34, cell.width, 44, 18, equipped < 0 ? muted : ivory);
                }
            }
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
                Text(option.Name, r.x + 41, r.y, r.width - 45, r.height, 18, current ? ink : ivory);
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
            Text(detail?.Text ?? "悬停查看效果，点击装入当前槽，或拖动到对应的专属槽。", x + 203, y + 598, 1104, 57, 18, ivory, true);
            Text(draft.Warning ?? "点击装入并选中下一空槽    /    同栏拖动交换    /    词条不占动作格",
                x + 28, y + 672, 895, 44, 17, draft.Warning != null ? gold : mint, true);
            Text("每种限装一次    /    Ctrl + Z 撤销    /    B 应用", x + 28, y + 715, 868, 38, 16, muted, true);
        }
    }
}
