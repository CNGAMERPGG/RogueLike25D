using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        internal WeaveDraft saved = new WeaveDraft(), draft;
        readonly Color violet = new Color(.79f, .69f, 1);
        static readonly Color[] weaveTints = {
            new Color(.86f, .9f, .93f), new Color(.5f, .96f, .58f), new Color(.34f, .76f, 1),
            new Color(.8f, .59f, 1), new Color(1, .77f, .29f)
        };
        static Color SlotColor(int grade) => weaveTints[Mathf.Clamp(grade, 0, weaveTints.Length - 1)];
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
            "....#..../..#####../#########/#...#...#/#..###..#/.#..#..#./.#.....#./..#...#../...###...",
            "....#..../.#..#..#./.#..#..#./###.#.###/.#.###.#./.#..#..#./....#..../....#..../.........",
            "....####./..###..../.##....../.#......./##....#../.#...###./.##...#../..###..../....####.",
            ".....##../....##.../...##..../..#####../....##.../...##..../..##...../.##....../.#.......",
            ".#..#..#./..#.#.#../...###.../..#####../#########/..#####../...###.../..#.#.#../.#..#..#."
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
            bool newCards = HasNewPerks(build.Loom);
            Button(newCards ? "[ B ]    新强化可查看" : "[ B ]    武技编织", w - 271, 74, 248, 43,
                () => toggleRules(true), newCards, 18);
            int last = -1, tick = State.Tick - 45;
            for (int row = 0; row < 3; row++)
            {
                int bar = saved.Order[row];
                var live = build.Bar(bar);
                if (live == null) continue;
                float y = 120 + 34 * row;
                Box(w - 271, y, 248, 33, panel);
                bool reversed = bar == 0 && build.Loom?.Reverse == true;
                Text(reversed ? "左键←" : bindings[bar], w - 270, y, 46, 32, 14, reversed ? gold : muted);
                float stride = Mathf.Min(32, 194f / live.Cards.Length);
                for (int j = 0; j < live.Cards.Length; j++)
                {
                    var c = live.Cards[j]; float cx = w - 220 + j * stride;
                    bool hot = j == live.Last && State.Tick - live.LastTick < 16;
                    float size = stride >= 24 ? 2 : 1.4f;
                    Box(cx, y + 2, stride - 2, 27, hot ? teal : ink);
                    var tint = build.Loom != null ? SlotColor(build.Loom.Grade(bar, j)) : mint;
                    Box(cx, y + 2, stride - 2, 2, tint);
                    Emblem(c.Move, cx + (stride - 2 - 9 * size) / 2, y + 16 - 4.5f * size, size, hot ? gold : tint);
                    if (j == live.Cursor) Box(cx, y + 29, stride - 2, 3, mint);
                }
                if (live.Last >= 0 && live.LastTick > tick) { last = bar; tick = live.LastTick; }
            }
            if (last < 0) return;
            var state = build.Bar(last);
            if (state.Last >= state.Cards.Length) return;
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
            if (link == WeaveLink.Input) return "独立起手";
            if (link == WeaveLink.End && index > 0 && cards[index - 1].Move == WeaveMove.Native)
                return bar == 2 ? "落地时" : "施放后";
            return WeavePlan.Links[(int)link];
        }

        static string ModsLabel(WeaveCard card, bool compact)
        {
            string first = WeavePlan.Mods[(int)card.Mod];
            if (card.Extra == WeaveMod.None) return card.Mod == WeaveMod.None && compact ? "·" : first;
            string second = WeavePlan.Mods[(int)card.Extra];
            return card.Mod == WeaveMod.None ? second : first + (compact ? "·" : " + ") + second;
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
            bool reverse = draft.Reverse(bar);
            Text(bindings[bar] + (bar == 0 ? reverse ? " · 逆序 ←" : " · 连击" : bar == 1 ? " · 主动" : " · 闪避"),
                r.x + 27, r.y + 6, 134, 39, reverse ? 17 : 20, reverse ? gold : active ? mint : ivory);
            Text(Self.Forge.Card(bar).Name + "  /  " + draft.Size(bar), r.x + 25, r.y + 43, 136, 35, 16, muted);
            int beat = 0;
            if (reverse)
            {
                beat = 1;
                foreach (var item in cards) if (item.Link == WeaveLink.Input) beat++;
            }
            for (int j = 0; j < draft.Size(bar); j++)
            {
                var cell = WeaveCell(row, j);
                float x = cell.x, y = cell.y, width = cell.width;
                bool compact = width < 120;
                bool hot = cell.Contains(pointer);
                int grade = draft.Loom?.Grade(bar, j) ?? 0;
                Color tint = SlotColor(grade);
                bool selected = !draft.PickingTraits && active && draft.Slot == j;
                Box(x, y, width, cell.height, hot && dragging ? mint : selected ? mint : hot ? ivory : teal);
                Box(x + 2, y + 2, width - 4, cell.height - 4, selected ? teal : ink);
                Box(x + 3, y + 2, width - 6, 4, tint);
                if (j >= cards.Length)
                {
                    bool open = bar == 0 || j == cards.Length;
                    Text(WeaveLoom.GradeName(grade), x, y + 10, width, 30, 14, tint);
                    Text(!open ? "待衔接" : dragging ? "放入" : "＋", x, y + 38, width, 39,
                        !open || dragging ? 15 : 23, hot && open ? mint : muted);
                    continue;
                }
                var card = cards[j]; bool input = card.Link == WeaveLink.Input;
                if (input) beat += reverse ? -1 : 1;
                string trigger = input ? (compact ? "#" + beat : "第 " + beat + " 次")
                    : (compact ? "" : "↳ ") + LinkLabel(cards, j, bar, card.Link);
                int cost = card.Move == WeaveMove.Native && bar == 1 ? Self.Forge.ArtCost :
                    draft.Loom?.Price(cards, bar, j) ?? card.Cost;
                bool excess = draft.Loom?.Overflow(cards, bar, j) == true;
                if (excess) Box(x + 3, y + 82, width - 6, 3, red);
                if (compact)
                {
                    if (input)
                    {
                        Text(trigger, x + 4, y + 8, width / 2, 21, 14, mint, true);
                        Text(cost + "", x + width * .54f, y + 8, width * .43f, 21, 14, excess ? red : gold);
                    }
                    else Text(trigger, x, y + 8, width, 21, 14, violet);
                    Text(CardName(Self.Forge, bar, card), x, y + 31, width, 28, width < 77 ? 15 : 17, ivory);
                }
                else
                {
                    Text(trigger, x + 5, y + 6, width - 62, 24, 14, input ? mint : violet, true);
                    Text(cost + " 战意", x + width - 59, y + 6, 56, 24, 14, excess ? red : gold);
                    Emblem(card.Move, x + 9, y + 35, 2, tint);
                    Text(CardName(Self.Forge, bar, card), x + 27, y + 26, width - 31, 35, 18, ivory);
                }
                string sub = card.Move == WeaveMove.Parry ? compact ? "0.15 秒" : "完美 0.15 秒" :
                    card.Move == WeaveMove.Native ? "装备原技" : ModsLabel(card, compact);
                Text(sub, x + 1, y + 59, width - 2, 24, compact ? 12 : 14, card.Mod == WeaveMod.None ? muted : tint);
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
        internal Rect WeaveCell(int row, int slot)
        {
            float stride = 876f / Mathf.Max(4, draft.Size(draft.Order[row]));
            return new Rect(BoardX + (slot < 0 ? 24 : 198 + stride * slot), BoardY + 60 + 95 * row,
                slot < 0 ? 166 : stride - 7, 88);
        }
        internal Rect PaletteCell(bool mod, int i)
        {
            float stride = 1208f / (mod ? WeavePlan.Mods.Length : WeavePlan.Moves.Length);
            return new Rect(BoardX + 120 + i * stride, BoardY + (mod ? 557 : 504), stride - 6, 45);
        }

        Token TokenAt(Vector2 point)
        {
            for (int row = 0; row < 3; row++)
            {
                int bar = draft.Order[row];
                if (WeaveCell(row, -1).Contains(point)) return new Token(Part.Handle, bar, 0);
                for (int slot = 0; slot < draft.Size(bar); slot++)
                    if (WeaveCell(row, slot).Contains(point) && (bar == 0 || slot <= draft.Bars[bar].Length))
                        return new Token(Part.Slot, bar, slot);
            }
            var trait = TraitAtPoint(point);
            if (draft.PickingTraits || draft.ViewingPerks || trait.Kind != Part.Outside) return trait;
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
                        if (src.Id >= draft.Bars[src.Bar].Length)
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
            Text("格子品质", x + 216, y + 6, 90, 45, 17, muted);
            for (int grade = 0; grade < weaveTints.Length; grade++)
            {
                float gx = x + 322 + grade * 71;
                Box(gx, y + 23, 11, 11, SlotColor(grade));
                Text(WeaveLoom.GradeName(grade), gx + 15, y + 6, 51, 45, 16, SlotColor(grade));
            }
            Text(draft.Reverse(0) ? "左键逆序  /  后招仍顺向" : "拖动换位  /  高品质格可放低阶招",
                x + 684, y + 6, 296, 45, 16, draft.Reverse(0) ? gold : muted);
            Button("撤销", x + 1000, y + 8, 139, 43, draft.CanUndo ? (Action)draft.Undo : null, false, 17);
            if (draft.PickingTraits)
                Button("清空本栏词条", x + 1151, y + 8, 175, 43, draft.ClearTraits, false, 17);
            else Button("重置" + bindings[bar] + "动作", x + 1151, y + 8, 175, 43, draft.ResetBar, false, 17);
            var target = TokenAt(pointer);
            for (int row = 0; row < 3; row++) DrawLane(row, target);

            for (int j = 0; j <= WeaveTraits.Weapon; j++) TraitRow(j);
            if (draft.ViewingPerks) PerkPanel();
            else if (draft.PickingTraits) TraitPicker(target);
            else ActionPicker(x, y, bar, slot, cards, card, b, target);
            if (waitingForFirstMove) Button("P  开局配装", x + 932, y + 676, 157, 64, () => { toggleRules(false); menu.ResetBuild(); }, false, 17);
            Button("应用并战斗  Enter", x + 1102, y + 669, 223, 77, () => toggleRules(false), true, 19);
            DragLabel();
        }

        static string PaletteHint(int grade, bool owned, string detail) =>
            WeaveLoom.GradeName(grade) + (owned ? "   /   " : "   /   未获得，通关抽卡可解锁。   ") + detail;
        void PaletteMark(Rect r, int grade, bool owned, bool fresh)
        {
            Color tint = SlotColor(grade);
            Box(r.x + 3, r.y + 2, r.width - 6, 3, tint);
            if (fresh) Box(r.xMax - 12, r.y + 7, 6, 6, gold);
            if (owned) return;
            // Pixel lock on run rewards. Its hit region still provides an explanation.
            Box(r.xMax - 15, r.y + 3, 12, 14, new Color(.04f, .12f, .15f));
            Box(r.xMax - 12, r.y + 4, 6, 2, tint);
            Box(r.xMax - 12, r.y + 6, 2, 4, tint);
            Box(r.xMax - 8, r.y + 6, 2, 4, tint);
            Box(r.xMax - 13, r.y + 9, 8, 6, tint);
        }

        void ActionPicker(float x, float y, int bar, int slot, WeaveCard[] cards, WeaveCard card, ForgeBuild b, Token target)
        {
            int start = slot;
            while (start > 0 && cards[start].Link != WeaveLink.Input) start--;
            int cost = bar == 1 ? b.GetArtCost(cards, start, b.ArtAuto && !b.Parallel) :
                b.Loom?.Total(cards, bar, start) ?? WeavePlan.Cost(cards, start);
            bool debt = b.Loom?.Has(LoomPerk.Debt) == true && cost > Self.Fury && cost <= Self.Fury + 30;
            bool payHealth = cost > Self.Fury && !debt && Self.Hp > .5f &&
                (b.Loom?.Has(LoomPerk.Sacrifice) == true || bar == 1 && b.Has(4, 17));
            string phrase = bar == 2 && cards[start].Move != WeaveMove.Native ? "闪避落地 → " : "";
            phrase += CardName(b, bar, cards[start]);
            for (int k = start + 1; k < cards.Length && cards[k].Link != WeaveLink.Input; k++)
                phrase += "   →   " + LinkLabel(cards, k, bar, cards[k].Link) + "接" + CardName(b, bar, cards[k]);
            int grade = draft.Loom?.Grade(bar, slot) ?? 0;
            bool excess = draft.Loom?.Overflow(cards, bar, slot) == true;
            Text(bindings[bar] + "  " + (slot + 1) + " 格  ·  " + WeaveLoom.GradeName(grade),
                x + 26, y + 392, 184, 46, 17, SlotColor(grade), true);
            Text(phrase, x + 215, y + 392, 776, 46, phrase.Length > 46 ? 15 : 18, ivory, true);
            string budget = debt ? "可透支" : payHealth ? "可耗血" : "当前 " + Mathf.FloorToInt(Self.Fury);
            string kind = WeavePlan.OnCounter(cards, start) ? "完美后" : "整组";
            string total = (excess ? "越阶  ·  " : "") + kind + " " + cost + " 战意  /  " + budget;
            Text(total, x + 987, y + 392, 341, 46, 17, Self.Fury < cost || excess ? red : gold);
            Box(x + 24, y + 439, 1303, 2, teal);

            string hint = WeavePlan.Details[(int)card.Move] + "   " + WeavePlan.ModDetails[(int)card.Mod];
            if (card.Extra != WeaveMod.None) hint += "   " + WeavePlan.ModDetails[(int)card.Extra];
            if (excess) hint = "本格越阶，战意消耗翻倍。 " + hint;
            Text("衔接", x + 28, y + 451, 86, 44, 18, muted, true);
            bool counter = draft.ParryAt(slot - 1);
            int visible = WeavePlan.Links.Length - 2 + (bar == 2 || counter ? 1 : 0);
            float pitch = (draft.CanAddCounter ? 833 : 1005) / (float)visible;
            int index = 0;
            for (int j = 0; j < WeavePlan.Links.Length; j++)
            {
                var link = (WeaveLink)j;
                if (link == WeaveLink.Perfect && bar != 2 || link == WeaveLink.PerfectParry && !counter) continue;
                bool owned = b.Loom == null || b.Loom.Allows(link);
                int tier = WeaveLoom.LinkGrade(link);
                float left = x + 120 + pitch * index++;
                var rect = new Rect(left, y + 451, pitch - 6, 44);
                bool hover = rect.Contains(pointer);
                var error = owned && (hover || slot > 0) ? draft.LinkError(link) : null;
                bool enabled = owned && error == null && (slot > 0 || link == WeaveLink.Input);
                Button(LinkLabel(cards, slot, bar, link), left, y + 451, rect.width, 44,
                    enabled ? (Action)(() => draft.Link(link)) : null, card.Link == link, pitch < 97 ? 15 : 16);
                PaletteMark(rect, tier, owned, owned && saved.Loom?.Allows(link) == false);
                if (hover) hint = PaletteHint(tier, owned, error ?? WeavePlan.LinkDetails[j]);
            }
            if (draft.CanAddCounter)
                Button(WeavePlan.OnCounter(cards, slot) ? "编辑完美弹反" : "＋ 完美弹反", x + 957, y + 451, 157, 44,
                    () => { if (WeavePlan.OnCounter(cards, slot)) draft.Select(bar, slot + 1); else draft.AddCounter(); }, false, 17);
            Button(bar == 0 && slot + 1 < cards.Length ? "换回普攻" : "拆下这张", x + 1124, y + 451, 200, 44,
                cards.Length > 1 ? (Action)draft.Remove : null, false, 17);

            for (int group = 0; group < 2; group++)
            {
                bool mod = group == 1;
                if (mod && draft.DoubleMod)
                {
                    Button("一", x + 26, y + 557, 40, 45, () => draft.SecondMod = false, !draft.SecondMod, 18);
                    Button("二", x + 71, y + 557, 40, 45, () => draft.SecondMod = true, draft.SecondMod, 18);
                }
                else Text(mod ? "通用修饰" : "共享动作", x + 28, y + (mod ? 557 : 504), 86, 45, 18, muted, true);
                var labels = mod ? WeavePlan.Mods : WeavePlan.Moves;
                for (int j = 0; j < labels.Length; j++)
                {
                    if (bar == 2 && !mod && j == (int)WeaveMove.Parry) continue;
                    var r = PaletteCell(mod, j);
                    bool hot = r.Contains(pointer);
                    bool on = j == (mod ? (int)(draft.SecondMod ? card.Extra : card.Mod) : (int)card.Move);
                    bool native = !mod && j == (int)WeaveMove.Native;
                    int tier = mod ? WeaveLoom.ModGrade((WeaveMod)j) : WeaveLoom.MoveGrade((WeaveMove)j);
                    bool owned = b.Loom == null || (mod ? b.Loom.Allows((WeaveMod)j) : b.Loom.Allows((WeaveMove)j));
                    string title = native ? "装备原技" : labels[j];
                    Box(r.x, r.y, r.width, r.height, on ? mint : hot ? gold : teal);
                    if (!on) Box(r.x + 1, r.y + 1, r.width - 2, r.height - 2, hot ? teal : ink);
                    Text(title, r.x, r.y + 3, r.width, r.height - 5, 16, on ? ink : !owned || native && bar == 0 ? muted : ivory);
                    bool fresh = owned && (mod ? saved.Loom?.Allows((WeaveMod)j) == false : saved.Loom?.Allows((WeaveMove)j) == false);
                    PaletteMark(r, tier, owned, fresh);
                    if (hot) hint = PaletteHint(tier, owned, mod ? WeavePlan.ModDetails[j] : WeavePlan.Details[j]);
                }
            }
            if (target.Kind == Part.Slot)
            {
                int tier = draft.Loom?.Grade(target.Bar, target.Id) ?? 0;
                var row = draft.Bars[target.Bar];
                hint = WeaveLoom.GradeName(tier) + "格   /   ";
                if (target.Id >= row.Length) hint += target.Bar == 0 ? "直接放入动作，中间的空格自动补普攻。" : "点击追加下一招。";
                else
                {
                    var move = row[target.Id];
                    hint += CardName(b, target.Bar, move) + "  ·  " + ModsLabel(move, false)
                        + "   /   所需品质 " + WeaveLoom.GradeName(WeaveLoom.Need(move)) + "   /   " + WeavePlan.Details[(int)move.Move];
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
                bar == 1 ? payHealth ? "可耗血补足战意，至少需保留半颗心。" : "使用装备主动技的冷却，战意不足时后招中止。" : "手动完美闪避返还 1 格。接招需先放闪避原技。";
            if (draft.Reverse(bar)) help = "起手从最右一组开始，组内照常衔接。中间空格用普攻补齐。";
            if (draft.DoubleMod) help = "点击「一 / 二」切换修饰槽，锁定的组件可在局内获得。";
            if (draft.ParryAt(start)) help = "正面前 0.15 秒完美，格挡成功刷新本键冷却。后招战意不足时跳过。";
            Text(help + "   /   B 应用   /   Esc 取消", x + 28, y + 705, 899, 52, 17, mint, true);
        }
    }
}
