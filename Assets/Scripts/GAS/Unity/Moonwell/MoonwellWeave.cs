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

        static string MoveName(ForgeBuild b, int bar, WeaveMove move)
        {
            if (move == WeaveMove.Native) return b.Card(bar).Name;
            if (move == WeaveMove.Parry && bar == 1 && b.Loom?.IsJourney == true) return "格挡";
            return WeavePlan.Moves[(int)move];
        }
        static string CardName(ForgeBuild b, int bar, WeaveCard c) => MoveName(b, bar, c.Move);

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

        static readonly string[] weaveTabs = { "左键  ·  攻击", "右键  ·  主动", "空格  ·  闪避", "武器" };
        static readonly WeaveMove[] tabIcons = { WeaveMove.Sweep, WeaveMove.Parry, WeaveMove.Native, WeaveMove.Weapon };
        void DrawTabs()
        {
            for (int bar = 0; bar < weaveTabs.Length; bar++)
            {
                Rect r = WeaveTab(bar);
                bool active = !draft.ViewingPerks && draft.Page == bar, hot = r.Contains(pointer);
                Color accent = active ? mint : hot ? gold : muted;
                Box(r.x, r.y, r.width, r.height, active ? teal : ink);
                Box(r.x, r.yMax - 4, r.width, 4, active || hot ? accent : teal);
                if (bar < 3)
                    for (int k = 0; k < 3; k++) Box(r.x + 14, r.y + 19 + k * 6, 12, 3, active ? mint : teal);
                Emblem(tabIcons[bar], r.x + 59, r.y + 14, 3, accent);
                string title = FirstLesson && bar == 1 ? "右键  ·  格挡" : weaveTabs[bar];
                Text(title, r.x + 99, r.y, 180, r.height - 4, 22, active || hot ? accent : ivory, true);
            }
        }

        void DrawLane(int row)
        {
            int bar = draft.Order[row];
            var cards = draft.Cards;
            bool reverse = draft.Reverse(bar);
            float x = BoardX, y = BoardY;
            string title = bar == 1 ? CardName(Self.Forge, bar, cards[0]) : Self.Forge.Card(bar).Name;
            Text(title, x + 25, y + 139, 192, 56, 24, ivory, true);
            string order = reverse ? "逆序   ←   从最后一组起手" : cards.Length + "  /  " + VisibleSlots(bar) + " 格";
            Text(order, x + 223, y + 139, 388, 56, 17, reverse ? gold : muted, true);
            TraitRow(bar);
            int beat = 0;
            if (reverse)
            {
                beat = 1;
                foreach (var item in cards) if (item.Link == WeaveLink.Input) beat++;
            }
            for (int j = 0; j < VisibleSlots(bar); j++)
            {
                var cell = WeaveCell(row, j);
                float cx = cell.x, cy = cell.y, width = cell.width;
                bool compact = width < 146, hot = cell.Contains(pointer);
                var tint = SlotColor(draft.Loom?.Grade(bar, j) ?? 0);
                bool selected = !draft.PickingTraits && draft.Slot == j;
                Box(cx, cy, width, cell.height, hot && dragging ? gold : selected ? mint : hot ? ivory : teal);
                Box(cx + 2, cy + 2, width - 4, cell.height - 4, selected ? teal : ink);
                Box(cx + 3, cy + 2, width - 6, 5, tint);
                if (j >= cards.Length)
                {
                    bool open = bar == 0 || j == cards.Length;
                    Text(open ? dragging ? "放入" : "＋" : "·", cx, cy + 6, width, cell.height - 7,
                        dragging ? 17 : 26, hot && open ? mint : muted);
                    continue;
                }
                var card = cards[j]; bool input = card.Link == WeaveLink.Input;
                if (input) beat += reverse ? -1 : 1;
                string trigger = input ? (compact ? "#" + beat : "第 " + beat + " 次")
                    : LinkLabel(cards, j, bar, card.Link);
                int cost = card.Move == WeaveMove.Native && bar == 1 ? Self.Forge.ArtCost :
                    draft.Loom?.Price(cards, bar, j) ?? card.Cost;
                bool excess = draft.Loom?.Overflow(cards, bar, j) == true;
                if (excess) Box(cx + 3, cell.yMax - 5, width - 6, 3, red);
                if (compact && !input) Text(trigger, cx, cy + 9, width, 24, 15, violet);
                else
                {
                    Text(trigger, cx + 9, cy + 9, width - (compact ? 54 : 75), 24, 15, input ? mint : violet, true);
                    Text(cost + (compact ? "" : " 战意"), cell.xMax - (compact ? 41 : 71), cy + 9,
                        compact ? 36 : 66, 24, 15, excess ? red : gold);
                }
                if (!compact) Emblem(card.Move, cx + 14, cy + 41, 2.5f, tint);
                Text(CardName(Self.Forge, bar, card), cx + (compact ? 0 : 36), cy + 34,
                    width - (compact ? 0 : 42), 37, compact ? 17 : 21, ivory);
                string sub = card.Move == WeaveMove.Parry ? compact ? "0.15 秒" : "完美格挡 0.15 秒" :
                    card.Move == WeaveMove.Native ? "装备原技" : card.Mod == WeaveMod.None ? "" : ModsLabel(card, compact);
                Text(sub, cx + 1, cy + 72, width - 2, 24, compact ? 13 : 15, card.Mod == WeaveMod.None ? muted : tint);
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
        int grabbedBar, grabbedSlot, grabbedTrait, grabbedSocket;
        bool switchedPage, grabbedSecond;
        internal void CancelWeaveDrag()
        {
            if (switchedPage)
            {
                draft.Select(grabbedBar, grabbedSlot);
                if (grabbedTrait >= 0) draft.FocusTrait(grabbedTrait, grabbedSocket);
                draft.SecondMod = grabbedSecond;
            }
            switchedPage = dragging = false;
            heldItem = default;
        }

        float BoardX => (w - 1220) / 2;
        float BoardHeight => FirstLesson ? 576 : 746;
        float BoardY => (h - BoardHeight) / 2;
        static Rect HiddenCell => new Rect(-200, -200, 0, 0);
        bool FirstLesson => draft.Loom?.IsJourney == true && draft.Loom.Stage == 1;
        int VisibleSlots(int bar) => FirstLesson ? draft.Bars[bar].Length : draft.Size(bar);

        internal Rect WeaveTab(int bar)
        {
            int row = bar == WeaveTraits.Weapon ? bar : Array.IndexOf(draft.Order, bar);
            return new Rect(BoardX + 24 + 295 * row, BoardY + 70, 287, 58);
        }
        internal Rect WeaveCell(int row, int slot)
        {
            int bar = draft.Order[row];
            if (slot < 0) return WeaveTab(bar);
            if (slot >= VisibleSlots(bar)) return HiddenCell;
            if (FirstLesson) return new Rect(BoardX + 24, BoardY + 154, 1172, 310);
            float stride = 1180f / Mathf.Max(4, VisibleSlots(bar));
            return new Rect(BoardX + 24 + stride * slot, BoardY + 202, stride - 8, 104);
        }
        bool InPalette(bool mod, int i) => mod ? draft.Loom?.Allows((WeaveMod)i) != false : draft.Offers((WeaveMove)i);
        internal Rect PaletteCell(bool mod, int id)
        {
            if (FirstLesson || draft.PickingTraits || draft.ViewingPerks || !InPalette(mod, id)) return HiddenCell;
            if (mod && !draft.HasModTarget) return HiddenCell;
            int shown = 0, at = 0;
            for (int i = 0; i < (mod ? WeavePlan.Mods : WeavePlan.Moves).Length; i++)
            {
                if (!InPalette(mod, i)) continue;
                if (i == id) at = shown;
                shown++;
            }
            if (shown < 2) return HiddenCell;
            float stride = Mathf.Min(158, 1078f / shown);
            return new Rect(BoardX + 124 + at * stride, BoardY + (mod ? 482 : 424), stride - 6, 49);
        }
        Token TokenAt(Vector2 point)
        {
            for (int page = 0; page < 4; page++)
                if (WeaveTab(page).Contains(point)) return new Token(Part.Handle, page, 0);
            if (draft.ViewingPerks) return default;
            if (draft.Page != WeaveTraits.Weapon)
            {
                int row = Array.IndexOf(draft.Order, draft.Bar);
                for (int slot = 0; slot < VisibleSlots(draft.Bar); slot++)
                    if (WeaveCell(row, slot).Contains(point) && (draft.Bar == 0 || slot <= draft.Cards.Length))
                        return new Token(Part.Slot, draft.Bar, slot);
            }
            if (FirstLesson) return default;
            var trait = TraitAtPoint(point);
            if (draft.PickingTraits || trait.Kind != Part.Outside) return trait;
            if (point.y < BoardY + 424 || point.y > BoardY + 531) return default;
            for (int j = 0; j < WeavePlan.Moves.Length; j++)
                if (PaletteCell(false, j).Contains(point)) return new Token(Part.Move, draft.Bar, j);
            for (int j = 0; j < WeavePlan.Mods.Length; j++)
                if (PaletteCell(true, j).Contains(point)) return new Token(Part.Modifier, draft.Bar, j);
            return default;
        }

        internal bool TakeWeave(Vector2 point)
        {
            var token = TokenAt(point);
            if (token.Kind == Part.Outside) return false;
            grabbedBar = draft.Bar; grabbedSlot = draft.Slot; grabbedSecond = draft.SecondMod;
            grabbedTrait = draft.TraitBar; grabbedSocket = draft.TraitSlot;
            grab = point;
            heldItem = token;
            dragging = false;
            draft.Warning = null;
            return true;
        }
        internal void TrackWeave(Vector2 point)
        {
            if (HoldingCard && (point - grab).sqrMagnitude >= 36) dragging = true;
            if (FirstLesson || !dragging || (heldItem.Kind != Part.Move && heldItem.Kind != Part.Modifier && heldItem.Kind != Part.Slot)) return;
            // Open the destination while the player is carrying an action. Commit
            // only after drop, so Esc, a lost focus or an invalid target is safe.
            for (int bar = 0; bar < 3; bar++)
            {
                if (bar == draft.Page || !WeaveTab(bar).Contains(point)) continue;
                switchedPage = true;
                draft.Select(bar, 0);
                return;
            }
        }
        internal void ReleaseWeave(Vector2 point)
        {
            TrackWeave(point);
            var src = heldItem;
            bool moved = dragging;
            var dest = TokenAt(point);
            CancelWeaveDrag();
            if (!moved)
            {
                switch (src.Kind)
                {
                    case Part.Socket: draft.FocusTrait(src.Bar, src.Id); break;
                    case Part.Trait: draft.EquipTrait(src.Bar, draft.TraitSlot, src.Id, true); break;
                    case Part.Handle: draft.OpenPage(src.Bar); break;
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
            if (src.Kind == Part.Socket || src.Kind == Part.Trait)
            {
                DropTrait(src, dest);
                return;
            }
            if (dest.Kind == Part.Socket)
            {
                draft.Warning = "这里是专属词条槽，请把动作放到下方的动作格。";
                return;
            }
            if (src.Kind == Part.Handle)
            {
                if (dest.Kind == Part.Handle || dest.Kind == Part.Slot) draft.Reorder(src.Bar, dest.Bar);
                return;
            }
            if (FirstLesson || dest.Kind != Part.Slot) return;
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
                case Part.Handle: title = weaveTabs[heldItem.Bar]; break;
                case Part.Slot:
                    var cards = draft.Bars[heldItem.Bar];
                    if (heldItem.Id >= cards.Length) return;
                    title = CardName(Self.Forge, heldItem.Bar, cards[heldItem.Id]); break;
                case Part.Move: title = MoveName(Self.Forge, heldItem.Bar, (WeaveMove)heldItem.Id); break;
                default: title = WeavePlan.Mods[heldItem.Id]; break;
            }
            float x = Mathf.Min(w - 176, pointer.x + 13), y = Mathf.Min(h - 56, pointer.y + 12);
            Panel(x, y, 166, 48, gold);
            Text(title, x, y, 166, 48, 18, gold);
        }
        // The first room has one action per binding. Keep the same tabs, but
        // teach the controls in the space used by the editable cards later on.
        void OpeningPage(int page)
        {
            float x = BoardX + 24, y = BoardY + 154;
            var blade = Self.Forge.Card(0);
            Color accent = PoolTint(page);
            string title = page == 0 ? "普通攻击" : page == 1 ? "格挡" : page == 2 ? "闪避" : blade.Name;
            string prompt = page == 0 ? "按住左键  ·  连续攻击" : page == 1 ? "按下右键  ·  迎击" :
                page == 2 ? "WASD  +  空格" : "当前武器";
            string details = page == 0 ? "朝鼠标方向挥动" + blade.Name + "。移动时也能连续出招。" :
                page == 3 ? blade.Text : Self.Forge.Card(page).Text;
            Box(x, y, 1172, 310, ink);
            Box(x + 372, y + 40, 3, 230, teal);
            Ring(new Vector2(x + 185, y + 244), 129, 3, teal, .21f);
            Ring(new Vector2(x + 185, y + 244), 109, 2, Fade(accent, .65f), .2f);
            var id = Self.Forge.Pose;
            if (page == WeaveTraits.Weapon)
            {
                var grip = new Vector2(x + 123, y + 193);
                var aim = new Vector2(1, -.78f);
                if (id == Skill.Twins) Hold(id, grip + new Vector2(25, 28), aim, 155, true);
                Hold(id, grip, aim, id == Skill.Twins ? 155 : 195);
            }
            else
            {
                var feet = new Vector2(x + (page == 2 ? 198 : 154), y + 242);
                bool twin = id == Skill.Twins, dash = page == 2;
                float length = id == Skill.Spear ? 153 : twin ? 91 : id == Skill.Magic ? 116 : 140;
                if (twin) Hold(id, feet + new Vector2(-20, -56), new Vector2(-1, .62f), length, true);
                SpriteAt(dash ? 0 : 1, page == 0 ? 6 : dash ? 1 : 0, feet, 156);
                Vector2 hand = page == 0 ? new Vector2(48, -40) : dash ? new Vector2(-40, -60) : new Vector2(32, -48);
                Vector2 direction = page == 0 ? new Vector2(1, -.14f) : dash ? new Vector2(-1, .24f) : new Vector2(.45f, -1);
                Hold(id, feet + hand, direction, dash ? Mathf.Min(length, 98) : length);
            }
            Emblem(tabIcons[page], x + 424, y + 50, 4, accent);
            Text(title, x + 485, y + 39, 640, 60, 33, ivory, true);
            Text(prompt, x + 425, y + 111, 700, 53, 22, accent, true);
            Text(details, x + 425, y + 175, 700, 89, 21, ivory, true);
        }

        void WeaveBoard()
        {
            float x = BoardX, y = BoardY;
            int page = draft.Page;
            var target = TokenAt(pointer);
            Box(0, 0, w, h, Fade(ink, .82f)); Panel(x, y, 1220, BoardHeight, teal);
            Text(preBattle ? "03   武技编织" : "武 技 编 织", x + 24, y + 3, 205, 60, 30, ivory, true);
            if (preBattle && FirstLesson) DisplayButton(x + 999, y + 11);
            string heading = preBattle ? "出战准备   /   " + Self.Forge.Card(0).Name :
                draft.Loom?.IsJourney == true ? "第 " + draft.Loom.Stage + " 关" : "兵刃大师";
            Text(heading, x + 230, y + 5, 408, 58, 19, muted, true);
            DrawTabs();
            if (FirstLesson)
            {
                if (draft.CanUndo) Button("撤销", x + 869, y + 11, 114, 44, draft.Undo, false, 17);
                OpeningPage(page);
            }
            else
            {
                if (draft.CanUndo) Button("撤销", x + 910, y + 12, 111, 43, draft.Undo, false, 17);
                PerkButton();
                if (draft.ViewingPerks) PerkPanel();
                else
                {
                    if (page < 3) DrawLane(Array.IndexOf(draft.Order, page));
                    else TraitRow(page);
                    if (draft.PickingTraits) TraitPicker(target);
                    else
                    {
                        Button("重置本栏", x + 1032, y + 12, 163, 43, draft.ResetBar, false, 17);
                        ActionPicker(x, y, page, draft.Slot, draft.Cards, draft.Selected, Self.Forge, target);
                    }
                }
            }
            float foot = y + BoardHeight - 87;
            Box(x + 24, foot, 1172, 2, teal);
            if (preBattle)
                Button("返回选武器", x + 24, foot + 15, 174, 55, menu.CancelSetup, false, 19);
            else
                Button("取消修改", x + 24, foot + 15, 174, 55,
                    () => { BeginRules(Self.Forge); toggleRules(false); }, false, 19);
            string help = FirstLesson || preBattle ? "WASD 移动     左键攻击     右键格挡     空格闪避" :
                "拖动卡片换位    /    拖至页签跨栏    /    Ctrl + Z 撤销";
            if (FirstLesson && draft.Warning != null) help = draft.Warning;
            Text(help, x + 206, foot + 12, 706, 62, 18, draft.Warning != null && FirstLesson ? gold : muted);
            Button(preBattle ? "保存并开战    Enter" : "应用并继续    Enter", x + 922, foot + 13, 274, 59,
                () => toggleRules(false), true, 21);
            DragLabel();
        }

        void PaletteMark(Rect r, int grade, bool fresh)
        {
            Box(r.x + 2, r.y + 2, r.width - 4, 4, SlotColor(grade));
            if (fresh) Box(r.xMax - 10, r.y + 9, 6, 6, gold);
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
            bool excess = draft.Loom?.Overflow(cards, bar, slot) == true;
            Text(phrase, x + 27, y + 309, 695, 46, phrase.Length > 40 ? 15 : 18, ivory, true);
            string budget = debt ? "可透支" : payHealth ? "可耗血" : "当前 " + Mathf.FloorToInt(Self.Fury);
            string total = (excess ? "双倍  ·  " : "") + "整组 " + cost + " 战意  /  " + budget;
            Text(total, x + 725, y + 309, 296, 46, 17, Self.Fury < cost || excess ? red : gold);
            if (cards.Length > 1)
                Button(bar == 0 && slot + 1 < cards.Length ? "换回普攻" : "拆下此招", x + 1032, y + 312, 164, 39, draft.Remove, false, 17);
            Box(x + 24, y + 356, 1172, 2, teal);

            string hint = WeavePlan.Details[(int)card.Move];
            if (card.Mod != WeaveMod.None) hint += "   " + WeavePlan.ModDetails[(int)card.Mod];
            if (card.Extra != WeaveMod.None) hint += "   " + WeavePlan.ModDetails[(int)card.Extra];
            if (excess) hint = "本格战意消耗翻倍。 " + hint;
            bool counter = draft.ParryAt(slot - 1);
            bool CanShow(WeaveLink link)
            {
                if (slot == 0 || b.Loom?.Allows(link) == false) return false;
                if (link == WeaveLink.Perfect) return bar == 2 && cards[slot - 1].Move == WeaveMove.Native;
                if (link == WeaveLink.PerfectParry) return counter;
                if (link == WeaveLink.Hit || link == WeaveLink.Crit || link == WeaveLink.Kill)
                    return !counter && cards[slot - 1].Move != WeaveMove.Native;
                return true;
            }
            int visible = 0;
            for (int i = 0; i < WeavePlan.Links.Length; i++) if (CanShow((WeaveLink)i)) visible++;
            if (visible > 1)
            {
                Text("衔接", x + 28, y + 367, 89, 48, 18, muted, true);
                float pitch = Mathf.Min(158, (draft.CanAddCounter ? 891f : 1078f) / visible);
                int at = 0;
                for (int j = 0; j < WeavePlan.Links.Length; j++)
                {
                    var link = (WeaveLink)j;
                    if (!CanShow(link)) continue;
                    var rect = new Rect(x + 124 + pitch * at++, y + 367, pitch - 6, 48);
                    var error = draft.LinkError(link);
                    Button(LinkLabel(cards, slot, bar, link), rect.x, rect.y, rect.width, rect.height,
                        error == null ? (Action)(() => draft.Link(link)) : null, card.Link == link, pitch < 97 ? 15 : 17);
                    PaletteMark(rect, WeaveLoom.LinkGrade(link), saved.Loom?.Allows(link) == false);
                    if (rect.Contains(pointer)) hint = error ?? WeavePlan.LinkDetails[j];
                }
            }
            else
            {
                string how = draft.Reverse(bar) ? "最后一组先出招，每组内仍按原顺序衔接。" :
                    bar == 0 ? "按住左键连续出招。战意不足时，改用武器攻击。" :
                    bar == 1 ? "每组使用右键的冷却。战意不足时，后招会中止。" : "闪避后出招。完美闪避返还一次闪避。";
                if (draft.ParryAt(start)) how = "正面格挡成功刷新冷却，起手 0.15 秒内可完美弹反。";
                if (b.Loom?.Stage == 2) how = "点击 ＋ 追加一招，点下方动作替换选中格。每次按键出一招。";
                Text(how, x + 28, y + 367, 954, 48, 18, muted, true);
            }
            if (draft.CanAddCounter)
                Button(WeavePlan.OnCounter(cards, slot) ? "编辑完美弹反" : "＋ 完美弹反", x + 1018, y + 367, 178, 48,
                    () => { if (WeavePlan.OnCounter(cards, slot)) draft.Select(bar, slot + 1); else draft.AddCounter(); }, false, 17);

            for (int group = 0; group < 2; group++)
            {
                bool mod = group == 1, labeled = false;
                var labels = mod ? WeavePlan.Mods : WeavePlan.Moves;
                for (int j = 0; j < labels.Length; j++)
                {
                    var r = PaletteCell(mod, j);
                    if (r.width <= 0) continue;
                    if (!labeled)
                    {
                        if (mod && draft.DoubleMod)
                        {
                            Button("一", x + 24, r.y, 43, r.height, () => draft.SecondMod = false, !draft.SecondMod, 18);
                            Button("二", x + 72, r.y, 43, r.height, () => draft.SecondMod = true, draft.SecondMod, 18);
                        }
                        else Text(mod ? "修饰" : "动作", x + 28, r.y, 89, r.height, 18, muted, true);
                        labeled = true;
                    }
                    bool hot = r.Contains(pointer);
                    bool on = mod ? WeaveDraft.CanModify(card.Move) && j == (int)(draft.SecondMod ? card.Extra : card.Mod)
                        : j == (int)card.Move;
                    int tier = mod ? WeaveLoom.ModGrade((WeaveMod)j) : WeaveLoom.MoveGrade((WeaveMove)j);
                    string title = mod ? labels[j] : MoveName(b, bar, (WeaveMove)j);
                    Box(r.x, r.y, r.width, r.height, on ? mint : hot ? gold : teal);
                    Box(r.x + 2, r.y + 2, r.width - 4, r.height - 4, on || hot ? teal : ink);
                    Text(title, r.x, r.y + 4, r.width, r.height - 5, r.width < 85 ? 15 : 17, on ? mint : ivory);
                    bool fresh = mod ? saved.Loom?.Allows((WeaveMod)j) == false : saved.Loom?.AllowsMove(bar, (WeaveMove)j) == false;
                    PaletteMark(r, tier, fresh);
                    if (hot) hint = mod ? WeavePlan.ModDetails[j] : WeavePlan.Details[j];
                    if (hot && mod && !WeaveDraft.CanModify(card.Move)) hint += "   请拖到攻击动作上。";
                }
            }
            if (target.Kind == Part.Slot)
            {
                if (target.Id >= cards.Length) hint = bar == 0 ? "把动作放到这里，中间的空格会补为普攻。" : "点击追加下一招，或把动作拖到这里。";
                else
                {
                    var move = cards[target.Id];
                    hint = CardName(b, bar, move) + "  ·  " + ModsLabel(move, false) + "    /    " + WeavePlan.Details[(int)move.Move];
                }
            }
            if (target.Kind == Part.Socket)
            {
                int id = draft.TraitAt(target.Bar, target.Id);
                hint = id >= 0 ? WeaveTraits.Get(target.Bar, id).Text : traitHelp[target.Bar] + "  点击装配。";
            }
            if (dragging) hint = heldItem.Kind == Part.Socket ? "拖到同一栏的其他专属槽可交换位置。"
                : heldItem.Kind == Part.Handle ? "拖到其他按键页签，调整页签和战斗 HUD 的顺序。"
                : heldItem.Kind == Part.Slot ? "拖至另一页签可跨栏。放到动作上交换，放到空位复制。"
                : "拖到目标卡槽松开，拖到面板外取消。";
            Box(x + 24, y + 542, 1172, 54, ink);
            Text(draft.Warning ?? hint, x + 37, y + 542, 1146, 54, 17, draft.Warning != null ? gold : ivory, true);
            int shown = 0;
            for (int j = 0; j < 4; j++)
            {
                var plan = Preset(bar, j);
                bool guard = bar == 1 && j == 0 && b.Loom?.IsJourney == true;
                if (guard) plan[0] = new WeaveCard(WeaveMove.Parry);
                if (draft.Check(bar, plan) != null) continue;
                if (shown == 0) Text("试配", x + 28, y + 605, 89, 43, 18, gold, true);
                Button(guard ? "格挡接冰环" : examples[bar, j], x + 124 + shown++ * 194, y + 605, 186, 43, () => draft.Set(plan), false, 17);
            }
        }
    }
}
