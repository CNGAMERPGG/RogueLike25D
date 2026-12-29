using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        internal bool useWeave = true, weaveTab;
        internal WeaveCard[] savedChain = WeavePlan.Example(1), draftChain;
        int chosen;
        readonly Color violet = new Color(.79f, .69f, 1);
        static readonly string[] presets = { "三段连招", "旋斩射剑气", "剑气送旋斩", "飞剑落锤" };
        static readonly string[] modInfo = { "保留动作本身的效果。", "命中附加流血。", "命中追加雷击，可与流血反应。", "命中附加寒冷，配合流血可冻结。", "向两侧各复制一份半伤动作。", "稍后在原地重放一次，威力 68%。" };
        static readonly string[] weaveIcons ={
            ".......#./......##./.....##../....##.../.#.##..../..##...../.###...../#...#..../.........",
            "......##./....####./...###.../..###..../.###...../.##....../##......./#......../.........",
            ".......##/.....####/......###/.....#.#./....#..../...#...../..#....../.#......./#........",
            "...####../.##....#./.#..###.#/#..#..#.#/#.#.#.#.#/#.#..#..#/.####..#./.#....##./..####...",
            "...###.../.....##../.##...##./...##..#./....#..##/...##..#./.##...##./.....##../...###...",
            "....#..../.#..#..#./..#.#.#../...###.../#########/...###.../..#.#.#../.#..#..#./....#....",
            "...##..../..####.../.######../..####.../...##..../...#...../..#...#../##..##.##/..##.....",
            "......##./.....##../....##.../...##..../..##...#./.##....#./.##...##./..#####../...###..."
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

        void WeaveHud(WeaveState live)
        {
            Button("[ B ]    武技编织", w - 271, 74, 248, 43, () => toggleRules(true), false, 18);
            int n = live.Cards.Length;
            float x = w - 147 - n * 18;
            Box(w - 271, 120, 248, 48, panel);
            for (int j = 0; j < n; j++)
            {
                var c = live.Cards[j]; float cx = x + j * 36;
                bool hot = j == live.Last && State.Tick - live.LastTick < 16;
                Box(cx, 127, 32, 32, hot ? teal : ink);
                Emblem(c.Move, cx + 7, 134, 2, hot ? gold : c.Link == WeaveLink.Input ? mint : violet);
                if (j == live.Cursor) Box(cx, 161, 32, 3, gold);
            }
            if (live.Last >= 0 && State.Tick - live.LastTick < 45)
            {
                var c = live.Cards[live.Last];
                Box(w - 271, 170, 248, 31, panel);
                Text(live.Fallback ? "战意不足 · 改用武器" : (c.Link == WeaveLink.Input ? "出招" : WeavePlan.Links[(int)c.Link]) + "  ·  " + c.Name, w - 271, 170, 248, 31, 16, live.Fallback ? gold : mint);
            }
        }
        void PickChain(int index)
        {
            draftChain = WeavePlan.Example(index);
            chosen = index == 0 ? 0 : 1;
        }
        void ShiftCard(int direction)
        {
            int dest = chosen + direction;
            if (dest < 0 || dest >= draftChain.Length) return;
            // Links belong to the positions, so swapping two cards reverses the carrier and payload.
            var a = draftChain[chosen]; var b = draftChain[dest];
            draftChain[chosen] = new WeaveCard(b.Move, a.Link, b.Mod);
            draftChain[dest] = new WeaveCard(a.Move, b.Link, a.Mod);
            chosen = dest;
        }
        void RemoveCard()
        {
            var old = draftChain;
            if (old.Length == 1) return;
            draftChain = new WeaveCard[old.Length - 1];
            Array.Copy(old, draftChain, chosen);
            Array.Copy(old, chosen + 1, draftChain, chosen, old.Length - chosen - 1);
            if (old[chosen].Link == WeaveLink.Input && chosen < draftChain.Length) draftChain[chosen].Link = WeaveLink.Input;
            chosen = Math.Min(chosen, draftChain.Length - 1);
        }
        bool AllowLink(WeaveLink link)
        {
            var config = (WeaveCard[])draftChain.Clone();
            config[chosen].Link = link;
            return WeavePlan.Valid(config);
        }
        void WeaveBoard()
        {
            float x = (w - 1296) / 2, y = (h - 748) / 2;
            var cards = draftChain;
            var current = cards[chosen];
            Box(0, 0, w, h, Fade(ink, .83f)); Panel(x, y, 1296, 748, teal);
            Text("武 技 编 织", x + 32, y + 14, 296, 59, 32, ivory, true);
            Text(Self.Forge.Card(0).Name + "   /   右键 " + Self.Forge.Card(1).Name + "   /   空格 " + Self.Forge.Card(2).Name, x + 339, y + 15, 696, 57, 18, muted, true);
            Button("切换至条件 Build", x + 1056, y + 20, 207, 46, () => weaveTab = false, false, 17);
            Box(x + 27, y + 79, 1242, 2, teal);

            Text("快速试配", x + 34, y + 96, 150, 45, 20, gold, true);
            for (int j = 0; j < 4; j++)
            {
                int preset = j;
                Button(presets[j], x + 172 + j * 224, y + 95, 211, 47, () => PickChain(preset), false, 18);
            }
            Text("左键循环", x + 1080, y + 96, 176, 45, 18, mint);
            int beat = 0;
            for (int j = 0; j < WeavePlan.Capacity; j++)
            {
                int index = j; float cx = x + 32 + j * 207, cy = y + 164;
                if (j >= cards.Length)
                {
                    if (j == cards.Length) Button("＋ 追加", cx, cy, 194, 144, () =>
                    {
                        Array.Resize(ref draftChain, index + 1); chosen = index;
                    }, false, 19);
                    else Box(cx, cy, 194, 144, Fade(teal, .28f));
                    continue;
                }
                var card = cards[j]; bool input = card.Link == WeaveLink.Input;
                if (input) beat++;
                var color = input ? mint : violet;
                var area = new Rect(cx, cy, 194, 144);
                buttons.Add((area, () => chosen = index));
                Box(cx, cy, 194, 144, chosen == j ? gold : area.Contains(pointer) ? ivory : teal);
                Box(cx + 2, cy + 2, 190, 140, chosen == j ? teal : ink);
                Text(input ? "左键   " + beat : "↳   " + WeavePlan.Links[(int)card.Link], cx + 14, cy + 6, 164, 33, 17, color, true);
                Emblem(card.Move, cx + 13, cy + 55, 4, color);
                Text(card.Name, cx + 56, cy + 46, 135, 46, 22, ivory);
                Text(card.Mod == WeaveMod.None ? "原式" : WeavePlan.Mods[(int)card.Mod], cx + 7, cy + 102, 87, 30, 16, color);
                Text(card.Cost + " 战意", cx + 94, cy + 102, 88, 30, 16, gold);
            }
            int start = chosen;
            while (start > 0 && cards[start].Link != WeaveLink.Input) start--;
            int cost = WeavePlan.Cost(cards, start);
            string phrase = cards[start].Name;
            for (int k = start + 1; k < cards.Length && cards[k].Link != WeaveLink.Input; k++)
                phrase += "  →  " + WeavePlan.Links[(int)cards[k].Link] + "接" + cards[k].Name;
            Text("这一招    " + phrase, x + 33, y + 316, 950, 49, 20, ivory, true);
            Text("合计 " + cost + " 战意", x + 1000, y + 316, 247, 49, 19, Self.Fury < cost ? red : gold);
            Box(x + 30, y + 368, 1236, 2, teal);
            Text("衔接", x + 32, y + 383, 105, 48, 19, muted, true);
            for (int j = 0; j < 3; j++)
            {
                var link = (WeaveLink)j;
                Button(chosen == 0 && j == 0 ? "左键起手" : WeavePlan.Links[j], x + 141 + j * 153, y + 384, 144, 45,
                    AllowLink(link) ? (Action)(() => draftChain[chosen].Link = link) : null, link == current.Link, 17);
            }
            Button("向左换位", x + 747, y + 384, 155, 45, chosen > 0 ? (Action)(() => ShiftCard(-1)) : null, false, 17);
            Button("向右换位", x + 917, y + 384, 155, 45, chosen + 1 < cards.Length ? (Action)(() => ShiftCard(1)) : null, false, 17);
            Button("拆下", x + 1087, y + 384, 171, 45, cards.Length > 1 ? (Action)RemoveCard : null, false, 17);
            Text("动作", x + 32, y + 442, 104, 46, 19, muted, true);
            for (int j = 0; j < WeavePlan.Moves.Length; j++)
            {
                var move = (WeaveMove)j;
                Button(WeavePlan.Moves[j], x + 141 + j * 141, y + 444, 131, 46, () => draftChain[chosen].Move = move, current.Move == move, 17);
            }
            Text("修饰", x + 32, y + 501, 103, 46, 19, muted, true);
            for (int j = 0; j < WeavePlan.Mods.Length; j++)
            {
                var mod = (WeaveMod)j;
                Button(WeavePlan.Mods[j], x + 141 + j * 188, y + 502, 178, 45, () => draftChain[chosen].Mod = mod, current.Mod == mod, 17);
            }
            Text(WeavePlan.Details[(int)current.Move] + "   " + modInfo[(int)current.Mod], x + 34, y + 554, 1224, 52, 17, ivory, true);
            Box(x + 30, y + 613, 1236, 2, teal);
            Text("金框为正在编辑的卡。交换位置保留衔接方式，每招最多接两次。", x + 34, y + 625, 836, 46, 18, mint, true);
            Text("左键可长按   /   战意不足改用武器   /   B 随时改招   /   Esc 取消", x + 34, y + 671, 830, 47, 17, muted, true);
            if (waitingForFirstMove) Button("P  开局配装", x + 840, y + 648, 165, 62, () => { toggleRules(false); menu.ResetBuild(); }, false, 17);
            Button("应用并战斗   Enter", x + 1018, y + 643, 243, 72, () => toggleRules(false), true, 19);
        }
    }
}
