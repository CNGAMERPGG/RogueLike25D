using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        internal WeaveDraft saved = new WeaveDraft(), draft;
        readonly Color violet = new Color(.79f, .69f, 1);
        static readonly string[] modInfo = { "保留动作本身的效果。", "命中附加流血。", "命中追加雷击，可与流血反应。", "命中附加寒冷，配合流血可冻结。", "向两侧各复制一份半伤动作。", "稍后在原地重放一次，威力 68%。" };
        static readonly string[] weaveIcons ={
            ".......#./......##./.....##../....##.../.#.##..../..##...../.###...../#...#..../.........",
            "......##./....####./...###.../..###..../.###...../.##....../##......./#......../.........",
            ".......##/.....####/......###/.....#.#./....#..../...#...../..#....../.#......./#........",
            "...####../.##....#./.#..###.#/#..#..#.#/#.#.#.#.#/#.#..#..#/.####..#./.#....##./..####...",
            "...###.../.....##../.##...##./...##..#./....#..##/...##..#./.##...##./.....##../...###...",
            "....#..../.#..#..#./..#.#.#../...###.../#########/...###.../..#.#.#../.#..#..#./....#....",
            "...##..../..####.../.######../..####.../...##..../...#...../..#...#../##..##.##/..##.....",
            "......##./.....##../....##.../...##..../..##...#./.##....#./.##...##./..#####../...###...",
            "....#..../...###.../..#.#.#../.#..#..#./#########/.#..#..#./..#.#.#../...###.../....#....",
            "....#..../..#####../#########/#...#...#/#..###..#/.#..#..#./.#.....#./..#...#../...###..."
        };
        void Emblem(WeaveMove move, float x, float y, float size, Color tint)
        {
            var data = weaveIcons[(int)move]; int col = 0, row = 0;
            foreach (char bit in data)
            {
                if (bit == '/') { col = 0; row++; continue; }
                if (bit == '#') Box(x + col * size, y + row * size, size, size, row < 3 ? ivory : tint);
                col++;
            }
        }
        void WeaveImpact(Cue cue, Vector2 p, float t)
        {
            bool cold = cue.Kind == "weaveFrost";
            float r = cue.Value * zoom * (cold ? .46f + .54f * t : .91f + .09f * t);
            var tint = Fade(cold ? new Color(.48f, .84f, 1) : mint, 1 - t);
            int rays = cold ? 10 : 3;
            for (int i = 0; i < rays; i++)
            {
                float a = i * 2 * Mathf.PI / rays + t * (cold ? .25f : 2.6f);
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (cold) Line(p + d * r * .6f, p + d * r, 4, tint);
                else
                {
                    Arc(p, d, r, .76f, 6, tint);
                    Arc(p, d, r * .85f, .49f, 3, Fade(ivory, .67f * (1 - t)));
                }
            }
            if (cold) Ring(p, r, 3, tint);
            else if ((p - ScreenPoint(Self.Pos)).magnitude > 40)
                SpriteAt(2, Mathf.Min(3, (int)(t * 4)), p, HeightAt(cue.From, 40), false, Fade(mint, (1 - t) * .65f));
        }

        static string CardName(ForgeBuild b, int bar, WeaveCard c) =>
            c.Move == WeaveMove.Native ? b.Card(bar).Name : c.Name;

        static string NextName(ForgeBuild b, int bar)
        {
            var live = b.Bar(bar);
            if (live == null) return b.Card(bar).Name;
            var c = live.Cards[live.Cursor];
            if (bar == 2)
            {
                if (c.Move != WeaveMove.Native) return "落地 · " + c.Name;
                int next = live.Cursor + 1;
                if (next < live.Cards.Length && live.Cards[next].Link != WeaveLink.Input)
                {
                    var action = live.Cards[next];
                    return (action.Link == WeaveLink.Perfect ? "完闪 · " : "落地 · ") + action.Name;
                }
            }
            return CardName(b, bar, c);
        }
        static readonly string[] lowEnergy = { "改用武器", "战意不足", "仅闪避" };
        void WeaveHud(ForgeBuild build)
        {
            Button("[ B ]    武技编织", w - 271, 74, 248, 43, () => toggleRules(true), false, 18);
            int last = -1, tick = State.Tick - 45;
            for (int row = 0; row < 3; row++)
            {
                int bar = saved.Order[row];
                var live = build.Bar(bar);
                if (live == null) continue;
                float y = 120 + 34 * row;
                Box(w - 271, y, 248, 33, panel);
                Text(bindings[bar], w - 270, y, 46, 32, 15, muted);
                for (int j = 0; j < live.Cards.Length; j++)
                {
                    var c = live.Cards[j]; float cx = w - 220 + j * 32;
                    bool hot = j == live.Last && State.Tick - live.LastTick < 16;
                    Box(cx, y + 2, 29, 27, hot ? teal : ink);
                    Emblem(c.Move, cx + 5, y + 6, 2, hot ? gold : c.Link == WeaveLink.Input ? mint : violet);
                    if (j == live.Cursor) Box(cx, y + 29, 29, 3, gold);
                }
                if (live.Last >= 0 && live.LastTick > tick) { last = bar; tick = live.LastTick; }
            }
            if (last < 0) return;
            var state = build.Bar(last);
            var card = state.Cards[state.Last];
            Box(w - 271, 223, 248, 31, panel);
            string label = state.Fallback ? lowEnergy[last] : CardName(build, last, card);
            Text(bindings[last] + "  ·  " + label, w - 271, 223, 248, 31, 16, state.Fallback ? gold : mint);
        }

        static readonly string[,] examples = {
            { "三段连招", "旋斩射剑气", "剑气送旋斩", "飞剑落锤" },
            { "原技接冰环", "钩刃接震地", "三重雷刃", "剑气送旋斩" },
            { "落地冰环", "完闪震地", "落地反击", "完闪剑气" }
        };
        static WeaveCard[] Preset(int bar, int id)
        {
            if (bar == 0) return WeavePlan.Example(id);
            var native = new WeaveCard(WeaveMove.Native);
            if (bar == 1)
            {
                if (id == 0) return new[] { native, new WeaveCard(WeaveMove.Frost, WeaveLink.End) };
                if (id == 1) return new[] { new WeaveCard(WeaveMove.Hook), new WeaveCard(WeaveMove.Quake, WeaveLink.End) };
                if (id == 2) return new[] { new WeaveCard(WeaveMove.Wave, WeaveLink.Input, WeaveMod.Triple), new WeaveCard(WeaveMove.Sweep, WeaveLink.Hit, WeaveMod.Thunder) };
                return new[] { new WeaveCard(WeaveMove.Wave), new WeaveCard(WeaveMove.Spin, WeaveLink.Hit) };
            }
            if (id == 0) return new[] { native, new WeaveCard(WeaveMove.Frost, WeaveLink.End) };
            if (id == 1) return new[] { native, new WeaveCard(WeaveMove.Quake, WeaveLink.Perfect) };
            if (id == 2) return new[] { new WeaveCard(WeaveMove.Sweep), new WeaveCard(WeaveMove.Spin, WeaveLink.Hit) };
            return new[] { native, new WeaveCard(WeaveMove.Wave, WeaveLink.Perfect, WeaveMod.Triple) };
        }

        static string LinkLabel(WeaveCard[] cards, int index, int bar, WeaveLink link)
        {
            if (link == WeaveLink.Input) return index == 0 ? "起手" : "再按一次";
            if (link == WeaveLink.End && index > 0 && cards[index - 1].Move == WeaveMove.Native)
                return bar == 2 ? "落地时" : "施放后";
            return WeavePlan.Links[(int)link];
        }

        void DrawLane(int row, Token target)
        {
            int bar = draft.Order[row];
            var r = WeaveCell(row, -1);
            var cards = draft.Bars[bar];
            bool active = draft.PickingTraits ? draft.TraitBar == bar : draft.Bar == bar;
            bool moving = dragging && heldItem.Kind == Part.Handle;
            var edge = moving && target.Bar == bar && (target.Kind == Part.Handle || target.Kind == Part.Slot)
                ? gold : active || r.Contains(pointer) ? mint : teal;
            Panel(r.x, r.y, r.width, r.height, edge);
            if (active) Box(r.x, r.y, 5, r.height, mint);
            for (int k = 0; k < 3; k++) Box(r.x + 14, r.y + 40 + k * 7, 16, 3, edge);
            Text(bindings[bar] + (bar == 0 ? " · 连击" : bar == 1 ? " · 主动" : " · 闪避"), r.x + 29, r.y + 6, 130, 39, 20, active ? mint : ivory);
            Text(Self.Forge.Card(bar).Name, r.x + 29, r.y + 43, 130, 35, 17, muted);
            int beat = 0;
            for (int j = 0; j < WeavePlan.Capacity; j++)
            {
                var cell = WeaveCell(row, j);
                float x = cell.x, y = cell.y;
                bool hot = cell.Contains(pointer);
                if (j >= cards.Length)
                {
                    bool next = j == cards.Length;
                    Box(x, y, cell.width, cell.height, hot && dragging ? teal : Fade(teal, next ? .52f : .18f));
                    if (next || hot) Text(dragging ? "＋ 放入" : "＋ 追加", x, y, cell.width, cell.height, 18, hot ? gold : muted);
                    continue;
                }
                var card = cards[j]; bool input = card.Link == WeaveLink.Input;
                bool selected = !draft.PickingTraits && active && draft.Slot == j;
                if (input) beat++;
                var color = input ? mint : violet;
                Box(x, y, cell.width, cell.height, hot && dragging ? mint : selected ? gold : hot ? ivory : teal);
                Box(x + 2, y + 2, cell.width - 4, cell.height - 4, selected ? teal : ink);
                string trigger = input ? "第 " + beat + " 次" : "↳ " + LinkLabel(cards, j, bar, card.Link);
                int cost = card.Move == WeaveMove.Native && bar == 1 ? Self.Forge.ArtCost : card.Cost;
                Text(trigger, x + 6, y + 2, 78, 25, 14, color, true);
                Text(cost + " 战意", x + 79, y + 2, 58, 25, 14, gold);
                Emblem(card.Move, x + 7, y + 34, 2, color);
                Text(CardName(Self.Forge, bar, card), x + 26, y + 25, 109, 36, 18, ivory);
                string sub = card.Move == WeaveMove.Parry ? "完美 0.15 秒" : card.Move == WeaveMove.Native ? "装备原技" : WeavePlan.Mods[(int)card.Mod];
                if (input && bar == 2 && card.Move != WeaveMove.Native) sub = "落地 · " + sub;
                Text(sub, x + 2, y + 57, 134, 28, 14, card.Mod == WeaveMod.None ? muted : color);
            }
        }
        enum Part { Outside, Handle, Slot, Move, Modifier, Socket, Trait }
        struct Token
        {
            public Part Kind;
            public int Bar, Id;
            public Token(Part kind, int bar, int id) { Kind = kind; Bar = bar; Id = id; }
        }
        Token heldItem;
        Vector2 grab;
        bool dragging;
        internal bool HoldingCard => heldItem.Kind != Part.Outside;
        internal void CancelWeaveDrag() { dragging = false; heldItem = default; }

        float BoardX => (w - 1350) / 2;
        float BoardY => (h - 780) / 2;
        internal Rect WeaveCell(int row, int slot) => new Rect(
            BoardX + (slot < 0 ? 24 : 198 + 146 * slot), BoardY + 60 + 95 * row, slot < 0 ? 166 : 139, 88);
        internal Rect PaletteCell(bool mod, int i) => new Rect(
            BoardX + 120 + i * (mod ? 202 : 120), BoardY + (mod ? 557 : 504), mod ? 194 : 112, 45);

        Token TokenAt(Vector2 point)
        {
            for (int row = 0; row < 3; row++)
            {
                int bar = draft.Order[row];
                if (WeaveCell(row, -1).Contains(point)) return new Token(Part.Handle, bar, 0);
                for (int slot = 0; slot < WeavePlan.Capacity; slot++)
                    if (WeaveCell(row, slot).Contains(point))
                        return new Token(Part.Slot, bar, Math.Min(slot, draft.Bars[bar].Length));
            }
            var trait = TraitAtPoint(point);
            if (draft.PickingTraits || trait.Kind != Part.Outside) return trait;
            for (int j = 0; j < WeavePlan.Moves.Length; j++)
                if ((draft.Bar != 2 || j != (int)WeaveMove.Parry) && PaletteCell(false, j).Contains(point)) return new Token(Part.Move, draft.Bar, j);
            for (int j = 0; j < WeavePlan.Mods.Length; j++)
                if (PaletteCell(true, j).Contains(point)) return new Token(Part.Modifier, draft.Bar, j);
            return default;
        }

        internal bool TakeWeave(Vector2 point)
        {
            var token = TokenAt(point);
            if (token.Kind == Part.Outside) return false;
            grab = point;
            heldItem = token;
            dragging = false;
            draft.Warning = null;
            return true;
        }
        internal void TrackWeave(Vector2 point)
        {
            if (HoldingCard && (point - grab).sqrMagnitude >= 36) dragging = true;
        }
        internal void ReleaseWeave(Vector2 point)
        {
            TrackWeave(point);
            var src = heldItem;
            bool moved = dragging;
            CancelWeaveDrag();
            if (!moved)
            {
                switch (src.Kind)
                {
                    case Part.Socket: draft.FocusTrait(src.Bar, src.Id); break;
                    case Part.Trait: draft.EquipTrait(src.Bar, draft.TraitSlot, src.Id, true); break;
                    case Part.Handle: draft.Select(src.Bar, 0); break;
                    case Part.Slot:
                        if (src.Id == draft.Bars[src.Bar].Length)
                            draft.Place(src.Bar, src.Id, src.Bar == 0 ? WeaveMove.Weapon : WeaveMove.Sweep);
                        else draft.Select(src.Bar, src.Id);
                        break;
                    case Part.Move: draft.Place(draft.Bar, draft.Slot, (WeaveMove)src.Id); break;
                    case Part.Modifier: draft.Modify(draft.Bar, draft.Slot, (WeaveMod)src.Id); break;
                }
                return;
            }
            var dest = TokenAt(point);
            if (src.Kind == Part.Socket || src.Kind == Part.Trait)
            {
                DropTrait(src, dest);
                return;
            }
            if (dest.Kind == Part.Socket)
            {
                draft.Warning = "这个槽只能放专属词条。点击槽位查看可用词条。";
                return;
            }
            if (src.Kind == Part.Handle)
            {
                if (dest.Kind == Part.Handle || dest.Kind == Part.Slot) draft.Reorder(src.Bar, dest.Bar);
                return;
            }
            if (dest.Kind != Part.Slot) return;
            if (src.Kind == Part.Slot && src.Id < draft.Bars[src.Bar].Length)
                draft.Move(src.Bar, src.Id, dest.Bar, dest.Id);
            if (src.Kind == Part.Move) draft.Place(dest.Bar, dest.Id, (WeaveMove)src.Id);
            if (src.Kind == Part.Modifier) draft.Modify(dest.Bar, dest.Id, (WeaveMod)src.Id);
        }
        void DragLabel()
        {
            if (!dragging) return;
            string title;
            switch (heldItem.Kind)
            {
                case Part.Socket:
                    int id = draft.TraitAt(heldItem.Bar, heldItem.Id);
                    if (id < 0) return;
                    title = WeaveTraits.Get(heldItem.Bar, id).Name; break;
                case Part.Trait: title = WeaveTraits.Get(heldItem.Bar, heldItem.Id).Name; break;
                case Part.Handle: title = bindings[heldItem.Bar] + " 整栏"; break;
                case Part.Slot:
                    var cards = draft.Bars[heldItem.Bar];
                    if (heldItem.Id >= cards.Length) return;
                    title = CardName(Self.Forge, heldItem.Bar, cards[heldItem.Id]); break;
                case Part.Move: title = WeavePlan.Moves[heldItem.Id]; break;
                default: title = WeavePlan.Mods[heldItem.Id]; break;
            }
            float x = Mathf.Min(w - 176, pointer.x + 13), y = Mathf.Min(h - 56, pointer.y + 12);
            Panel(x, y, 166, 48, gold);
            Text(title, x, y, 166, 48, 18, gold);
        }
        void WeaveBoard()
        {
            float x = BoardX, y = BoardY;
            int bar = draft.Bar, slot = draft.Slot;
            var cards = draft.Cards;
            var card = draft.Selected;
            var b = Self.Forge;
            Box(0, 0, w, h, Fade(ink, .83f)); Panel(x, y, 1350, 780, teal);
            Text("武 技 编 织", x + 24, y + 1, 223, 56, 30, ivory, true);
            Text("拖行头或卡片排序    /    点击右侧专属槽和下方武器栏装配词条", x + 238, y + 5, 754, 49, 18, muted, true);
            Button("撤销", x + 1000, y + 8, 139, 43, draft.CanUndo ? (Action)draft.Undo : null, false, 17);
            if (draft.PickingTraits)
                Button("清空本栏词条", x + 1151, y + 8, 175, 43, draft.ClearTraits, false, 17);
            else Button("重置" + bindings[bar] + "动作", x + 1151, y + 8, 175, 43, () => draft.Set(WeavePlan.Default(bar)), false, 17);
            var target = TokenAt(pointer);
            for (int row = 0; row < 3; row++) DrawLane(row, target);

            for (int j = 0; j <= WeaveTraits.Weapon; j++) TraitRow(j);
            if (draft.PickingTraits) TraitPicker(target);
            else ActionPicker(x, y, bar, slot, cards, card, b, target);
            if (waitingForFirstMove) Button("P  开局配装", x + 932, y + 676, 157, 64, () => { toggleRules(false); menu.ResetBuild(); }, false, 17);
            Button("应用并战斗  Enter", x + 1102, y + 669, 223, 77, () => toggleRules(false), true, 19);
            DragLabel();
        }

        void ActionPicker(float x, float y, int bar, int slot, WeaveCard[] cards, WeaveCard card, ForgeBuild b, Token target)
        {
            int start = slot;
            while (start > 0 && cards[start].Link != WeaveLink.Input) start--;
            int cost = bar == 1 ? b.GetArtCost(cards, start, b.ArtAuto && !b.Parallel) : WeavePlan.Cost(cards, start);
            bool payHealth = bar == 1 && cost > Self.Fury && b.Has(4, 17) && Self.Hp > .5f;
            string phrase = bar == 2 && cards[start].Move != WeaveMove.Native ? "闪避落地 → " : "";
            phrase += CardName(b, bar, cards[start]);
            for (int k = start + 1; k < cards.Length && cards[k].Link != WeaveLink.Input; k++)
                phrase += "   →   " + LinkLabel(cards, k, bar, cards[k].Link) + "接" + CardName(b, bar, cards[k]);
            Text(bindings[bar] + "    " + phrase, x + 29, y + 392, 964, 46, 20, ivory, true);
            string total = payHealth ? "战意不足 · 消耗半颗心" : "这一招 " + cost + " 战意    /    当前 " + Mathf.FloorToInt(Self.Fury);
            if (WeavePlan.OnCounter(cards, start)) total = "完美时消耗 " + cost + " 战意  /  当前 " + Mathf.FloorToInt(Self.Fury);
            Text(total, x + 1010, y + 392, 318, 46, 18, Self.Fury < cost ? red : gold);
            Box(x + 24, y + 439, 1303, 2, teal);

            Text("衔接", x + 28, y + 451, 86, 44, 18, muted, true);
            bool counter = draft.ParryAt(slot - 1);
            for (int j = 0; j < (bar == 2 || counter ? 4 : 3); j++)
            {
                var link = counter && j == 3 ? WeaveLink.PerfectParry : (WeaveLink)j;
                Button(LinkLabel(cards, slot, bar, link), x + 120 + 157 * j, y + 451, 148, 44,
                    draft.Link(link, true) ? (Action)(() => draft.Link(link, false)) : null, card.Link == link, 17);
            }
            if (draft.CanAddCounter)
                Button(WeavePlan.OnCounter(cards, slot) ? "编辑完美弹反后招" : "＋ 完美弹反", x + 763, y + 451, 296, 44,
                    () => { if (WeavePlan.OnCounter(cards, slot)) draft.Select(bar, slot + 1); else draft.AddCounter(); }, false, 17);
            else Text("一次按键最多接两招", x + 763, y + 451, 296, 44, 17, muted);
            Button("拆下这张", x + 1100, y + 451, 224, 44, cards.Length > 1 ? (Action)draft.Remove : null, false, 17);

            string hint = WeavePlan.Details[(int)card.Move] + "   " + modInfo[(int)card.Mod];
            for (int group = 0; group < 2; group++)
            {
                bool mod = group == 1;
                Text(mod ? "通用修饰" : "共享动作", x + 28, y + (mod ? 557 : 504), 86, 45, 18, muted, true);
                var labels = mod ? WeavePlan.Mods : WeavePlan.Moves;
                for (int j = 0; j < labels.Length; j++)
                {
                    if (bar == 2 && !mod && j == (int)WeaveMove.Parry) continue;
                    var r = PaletteCell(mod, j);
                    bool hot = r.Contains(pointer);
                    bool on = j == (mod ? (int)card.Mod : (int)card.Move);
                    bool native = !mod && j == (int)WeaveMove.Native;
                    string title = native ? "装备原技" : labels[j];
                    Box(r.x, r.y, r.width, r.height, on ? mint : hot ? gold : teal);
                    if (!on) Box(r.x + 1, r.y + 1, r.width - 2, r.height - 2, hot ? teal : ink);
                    Text(title, r.x, r.y, r.width, r.height, 17, on ? ink : native && bar == 0 ? muted : ivory);
                    if (hot) hint = mod ? modInfo[j] : WeavePlan.Details[j];
                }
            }
            if (target.Kind == Part.Socket)
            {
                int id = draft.TraitAt(target.Bar, target.Id);
                hint = id >= 0 ? WeaveTraits.Get(target.Bar, id).Text : traitHelp[target.Bar] + "  点击装配。";
            }
            if (dragging) hint = heldItem.Kind == Part.Socket ? "拖到同一栏的其他专属槽可交换位置。"
                : heldItem.Kind == Part.Handle ? "拖到另一行可调整显示顺序，按键不变，战斗 HUD 同步排序。"
                : heldItem.Kind == Part.Slot ? "行内移动保留槽位的触发条件。跨行拖到卡片上交换，拖到空位复制。"
                : "拖到目标卡槽松开，拖到面板外取消。";
            Text(draft.Warning ?? hint, x + 28, y + 603, 1295, 43, 17, draft.Warning != null ? gold : ivory, true);
            Text("试配", x + 28, y + 649, 86, 46, 18, gold, true);
            for (int j = 0; j < 4; j++)
            {
                int preset = j;
                Button(examples[bar, j], x + 120 + j * 196, y + 649, 186, 46, () => draft.Set(Preset(bar, preset)), false, 17);
            }
            string help = bar == 0 ? "可长按连击，战意不足改用武器攻击。" :
                bar == 1 ? payHealth ? "空匣印生效，战意不足时消耗半颗心。" : "使用装备主动技的冷却，战意不足不出招。" : "手动完美闪避返还 1 格。接招需先放闪避原技。";
            if (draft.ParryAt(start)) help = "正面前 0.15 秒完美，格挡成功刷新本键冷却。后招战意不足时跳过。";
            Text(help + "   /   B 应用   /   Esc 取消", x + 28, y + 705, 899, 52, 17, mint, true);
        }
    }
}
