using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        internal bool forgeMode = true;
        internal ForgeBuild setupBuild = new ForgeBuild { Art = 3 };
        int browse = -1, page, socket;
        static readonly string[] mouseBindings = { "左键", "右键", "空格" };
        static readonly string[] padBindings = { "RT", "LT", "LB" };
        string[] bindings => padMode ? padBindings : mouseBindings;
        static string Info(ForgeCard c, int group)
        {
            if (group == 0) return $"{c.Tag}    {c.Rate:0.##} 击 / 秒    {c.Power:0%} 攻击力";
            if (group == 1) return c.Tag + "    基础冷却 " + (c.Rate * .78f).ToString("0.##") + " 秒";
            return group == 2 ? c.Tag + "    每格 " + c.Rate + " 秒" : c.Tag;
        }
        internal bool CloseBrowser()
        {
            if (browse < 0) return false;
            browse = -1;
            return true;
        }
        void ChangeSlot(int group, int index = 0) { browse = group; socket = index; page = 0; }
        void ForgeSetup(float x, float y, int free)
        {
            float col = x + 505, top = y + 78; var b = setupBuild;
            Panel(col, top, 805, 580, teal);
            if (browse >= 0) { BrowseForge(col, top, b); return; }
            Text(b.Lab ? "战士    /    全部槽位开放" : "战士    /    本局起手", col + 25, top + 12, 510, 47, 25, gold, true);
            Button(b.Lab ? "恢复闯关槽位" : "开放全部槽位", col + 602, top + 12, 178, 43, () =>
            {
                setupBuild = new ForgeBuild { Weapon = b.Weapon, Art = b.Art, Step = b.Step, Lab = !b.Lab, Flow = b.Flow };
            }, false, 18);
            for (int g = 0; g < 3; g++)
            {
                int index = g; var c = b.Card(g); float yy = top + 70 + g * 111;
                Box(col + 20, yy, 765, 104, ink);
                Button(bindings[g] + "    " + c.Name, col + 30, yy + 13, 200, 77, () => ChangeSlot(index), false, 20);
                Text(Info(c, g), col + 251, yy + 3, 515, 33, 18, mint, true);
                Text(c.Text, col + 251, yy + 33, 515, 65, 17, ivory, true);
            }
            if (b.Weapon == 1) Button(b.Split ? "分路附魔" : "统一附魔", col + 413, top + 12, 177, 43, () => b.Split = !b.Split, false, 17);
            if (b.Lab)
            {
                for (int g = 3; g <= 6; g++)
                {
                    int group = g; float yy = top + 405 + (g - 3) * 41;
                    Text(ForgeCatalog.Names[g], col + 26, yy, 115, 39, 16, muted, true);
                    for (int j = 0; j < ForgeBuild.Limit(g, 0, true); j++)
                    {
                        int k = j, id = b.Mods[ForgeBuild.Start(g) + j];
                        Button(id < 0 ? "＋" : ForgeCatalog.Get(g, id).Name, col + 130 + j * 159, yy, 152, 36, () => ChangeSlot(group, k), false, 16);
                    }
                }
            }
            else
            {
                Button("起手附魔   /   " + ForgeCatalog.Get(3, b.Mods[0]).Name, col + 20, top + 412, 286, 49, () => ChangeSlot(3), false, 18);
                Text(ForgeCatalog.Get(3, b.Mods[0]).Text, col + 328, top + 411, 450, 51, 17, ivory, true);
                Text("快速搭配", col + 28, top + 479, 130, 36, 18, gold, true);
                Button("三相风暴", col + 136, top + 478, 194, 57, () => setupBuild = new ForgeBuild { Art = 3 }, false, 18);
                Button("盾反流", col + 347, top + 478, 194, 57, () => setupBuild = new ForgeBuild { Weapon = 17, Art = 2, Step = 7 }, false, 18);
                Button("重剑核爆", col + 558, top + 478, 215, 57, () => setupBuild = new ForgeBuild { Weapon = 8, Art = 13, Step = 8 }, false, 18);
                Text("更换武器、主动或闪避只需点击它的名称。", col + 26, top + 537, 720, 31, 16, muted, true);
            }
            Text("WASD 移动    /    左键连击    /    右键主动    /    空格闪避    /    F 祭坛", x, y + 672, 975, 44, 20, ivory, true);
            Text(b.Lab ? "试配示例    五拍 ＋ 量锋 ＋ 折返乘算 ＋ 蓄存。或用危险感知 ＋ 改写入口 ＋ 事件调用。" : "每关在祭坛三选一。第 5、10、15 和 19 关必有新武器，集市可锻造升品。", x, y + 717, 985, 40, 17, muted, true);
            Button(free == 0 ? "进入月泉神殿  →" : "还需分配 " + free + " 点", x + 1000, y + 680, 310, 66, free == 0 ? menu.StartTrial : (Action)null, free == 0, 24);
        }
        void BrowseForge(float x, float y, ForgeBuild b)
        {
            int g = browse, slot = ForgeBuild.Start(g) + socket;
            int count = b.Lab || g != 3 ? ForgeCatalog.Count(g) : 8;
            int current = g < 3 ? b.Index(g) : b.Mods[slot], inspect = current;
            int pages = (count + 11) / 12;
            Text(ForgeCatalog.Names[g] + "   /   " + (page + 1) + " · " + pages, x + 28, y + 12, 340, 56, 24, gold, true);
            if (g >= 3 && b.Lab) Button("卸下", x + 383, y + 19, 100, 43, () => { b.Mods[slot] = -1; browse = -1; });
            Button("‹", x + 503, y + 19, 53, 43, () => page = (page + pages - 1) % pages);
            Button("›", x + 565, y + 19, 53, 43, () => page = (page + 1) % pages);
            Button("返回", x + 636, y + 19, 144, 43, () => browse = -1);
            for (int j = 0; j < 12 && j + page * 12 < count; j++)
            {
                int id = j + page * 12; var c = ForgeCatalog.Get(g, id);
                string prefix = g == 0 ? c.Tag + "  ·  " : "";
                if (Button(prefix + c.Name, x + 25 + (j % 3) * 255, y + 87 + (j / 3) * 77, 244, 66, () =>
                {
                    if (g == 0) b.Weapon = id;
                    else if (g == 1) b.Art = id;
                    else if (g == 2) b.Step = id;
                    else
                    {
                        int old = Array.IndexOf(b.Mods, id, ForgeBuild.Start(g), ForgeBuild.Limit(g, 20, true));
                        if (old >= 0) b.Mods[old] = b.Mods[slot];
                        b.Mods[slot] = id;
                    }
                    browse = -1;
                }, current == id, 18)) inspect = id;
            }
            Box(x + 24, y + 403, 756, 151, ink);
            if (inspect < 0) { Text("悬停预览效果，点击装配", x + 24, y + 420, 755, 105, 21, muted); return; }
            var item = ForgeCatalog.Get(g, inspect);
            Text(item.Name + "     " + Info(item, g), x + 46, y + 412, 720, 38, 20, mint, true);
            Text((g == 0 ? ForgeCatalog.Styles[inspect / 3] + "。" : "") + item.Text, x + 46, y + 449, 710, 94, 19, ivory, true);
        }
        void ForgeHud(Fighter f, float row)
        {
            var b = f.Forge;
            bool automatic = b.ArtAuto && !b.Parallel;
            int cost = b.ArtOpeningCost(automatic);
            int life = b.HalfHeartsDue(cost, f.Fury, f.Hp, automatic, b.BloodArt, true);
            for (int column = 0; column < 3; column++)
            {
                int i = saved.Order[column];
                float x = w / 2 - 322 + column * 216;
                bool auto = i == 1 && b.ArtAuto || i == 2 && b.DodgeAuto;
                var cd = i == 0 ? f.Cd[3] : i == 1 ? f.Cd[1] : f.Cd[4];
                string status;
                bool leftGuard = i == 0 && f.BasicLength <= 0 && cd > 0 && b.Weave != null;
                if (leftGuard) status = cd.ToString("0.0") + " 秒";
                else if (i == 0) status = b.Weave != null ? "下一招" : "第 " + b.Count + " 刀";
                else if (i == 2) status = f.Dodges + " / 2";
                else if (cd > 0) status = cd.ToString("0.0") + " 秒";
                else if (b.BloodArt && automatic) status = "仅限手动";
                else if (b.BloodArt && f.Hp <= .5f) status = "生命不足";
                else if (life < 0) status = "战意不足";
                else if (life > 0) status = life == 1 ? "消耗半心" : "消耗一心";
                else status = cost > 0 && f.Fury < cost ? "透支战意" : "就绪";
                Panel(x, row - 94, 208, 78, auto ? gold : teal);
                Text((auto ? b.Parallel ? "手动+自动" : "自动" : bindings[i]) + "    " + status, x, row - 91, 208, 27, 16, auto ? gold : mint);
                Text(NextName(b, i), x, row - 66, 208, 38, 21, ivory);
                Bar(x + 5, row - 23, 198, 6, 1 - cd / (leftGuard ? WeavePlan.LeftParryCooldown : i == 0 ? Mathf.Max(.01f, f.BasicLength) : i == 1 ? b.ArtPeriod : f.DodgeInterval), mint);
            }
            Box(23, 141, 344, 31, panel);
            Text("战意 " + Mathf.FloorToInt(f.Fury) + (b.Depth == 0 && b.Weapon != 8 ? "" : "   ·   深度 " + b.Depth + (b.Weapon == 8 ? " / 100" : "")), 34, 141, 320, 31, 17, gold, true);
        }
        void ForgePause()
        {
            var b = Self.Forge; float x = (w - 1080) / 2, y = (h - 700) / 2;
            Box(0, 0, w, h, Fade(ink, .78f)); Panel(x, y, 1080, 700, teal);
            Text("当前配装     /     第 " + State.Room + " 关        " + Self.Gold + " 金", x + 38, y + 18, 680, 49, 27, gold, true);
            DisplayButton(x + 842, y + 20);
            string hint = "悬停词条查看详细效果。自动化需要信号、事件调用和改写入口，并联可恢复手动。";
            for (int g = 0; g < 3; g++)
            {
                var c = b.Card(g); float yy = y + 77 + g * 79;
                Text(bindings[g] + "    " + c.Name, x + 38, yy, 236, 72, 21, mint, true);
                Text((g == 1 ? c.Tag + "   冷却 " + b.ArtPeriod.ToString("0.##") + " 秒    战意 " + b.ArtCost : Info(c, g)) + "\n" + c.Text, x + 272, yy, 770, 73, 17, ivory, true);
            }
            if (b.Loom != null) AcquiredPerks(b, x, y);
            else
            {
                for (int g = 3; g <= 6; g++)
                {
                    float yy = y + 326 + (g - 3) * 50;
                    Text(ForgeCatalog.Names[g], x + 38, yy, 135, 43, 19, gold, true);
                    for (int j = 0; j < ForgeBuild.Limit(g, State.Room, b.Lab); j++)
                    {
                        int id = b.Mods[ForgeBuild.Start(g) + j];
                        var area = new Rect(x + 188 + j * 209, yy, 202, 42);
                        Box(area.x, yy, 202, 42, ink);
                        var c = id < 0 ? null : ForgeCatalog.Get(g, id);
                        Text(c?.Name ?? "空槽", area.x, yy, 202, 42, 17, id < 0 ? muted : mint);
                        if (c != null && area.Contains(pointer)) hint = c.Text;
                    }
                }
                Text(hint, x + 38, y + 526, 1004, 45, 17, ivory, true);
                Text($"调用基础概率 {b.CallChance}%    /    唤醒 {b.AutoChance}%    /    每 5 深度 +1%    /    闪避最多 2 格", x + 38, y + 570, 1004, 31, 16, muted, true);
            }
            if (!remote) Button(padMode ? "武技编织    Y" : "武技编织    B", x + 42, y + 619, 274, 56, () => toggleRules(true));
            if (!remote) Button("重新配装并重开", x + 399, y + 619, 282, 56, menu.ResetBuild);
            Button("继续战斗", x + 761, y + 619, 274, 56, () => paused = false, true);
        }
        void ForgeChoice(float x, float y)
        {
            var b = Self.Forge;
            if (b.Loom != null) { LoomChoice(x, y, b); return; }
            Text("月泉祭坛    /    选择一项强化", x - 600, y - 336, 1200, 68, 32, gold);
            Text(b.Card(0).Name + "    ·    " + b.Card(1).Name + "    ·    " + b.Card(2).Name, x - 595, y - 272, 1190, 38, 19, mint);
            for (int j = 0; j < b.Deals.Length; j++)
            {
                int i = j, g = b.Deals[i] / 100, id = b.Deals[i] % 100;
                var c = ForgeCatalog.Get(g, id);
                float left = x - 576 + i * 392;
                bool full = b.Slot(g, State.Room) < 0;
                var tone = replacing == i ? gold : g == 6 ? new Color(.8f, .72f, 1) : mint;
                Panel(left, y - 202, 368, 356, tone);
                Text(ForgeCatalog.Names[g], left, y - 192, 368, 40, 18, tone);
                Text(c.Name, left, y - 144, 368, 49, 27, ivory);
                Text(g < 3 ? "替换 " + b.Card(g).Name : full ? "槽位已满 · 自选替换" : "直接装入空槽", left, y - 86, 368, 34, 17, gold);
                Text(c.Text, left + 26, y - 50, 316, 125, 19, ivory);
                Button("[ " + (i + 1) + " ]   " + (full ? "选择替换位置" : "选择"), left + 24, y + 82, 320, 51, () => menu.Pick(i), replacing == i);
            }
            if (replacing >= 0)
            {
                int g = b.Deals[replacing] / 100, n = ForgeBuild.Limit(g, State.Room, b.Lab);
                for (int j = 0; j < n; j++)
                {
                    int slot = j; var c = ForgeCatalog.Get(g, b.Mods[ForgeBuild.Start(g) + j]);
                    Button("换下 " + c.Name, x - n * 132 + j * 264, y + 189, 250, 52, () => menu.Pick(replacing, slot), false, 18);
                }
                Button("返回    Esc", x - 129, y + 265, 258, 49, () => replacing = -1);
            }
            else Button("跳过    X", x - 136, y + 221, 272, 53, menu.Skip);
        }
        // Use the actual hand/tip anchors from the pose library for weapon attachments.
        void ForgeEdge(Fighter f, Vector2 hand, Vector2 tip)
        {
            var b = f.Forge;
            Vector2 d = (tip - hand).normalized, side = new Vector2(-d.y, d.x);
            int k = b.Family;
            Color color = b.Weapon % 3 == 0 ? gold : b.Weapon % 3 == 1 ? mint : new Color(.82f, .65f, 1);
            if (k == 0 && b.Weapon == 1)
            {
                Line(hand, tip + side * 6, 2, red); Line(hand, tip - side * 6, 2, mint);
            }
            if (k == 5) { Ring(hand - side * 10, 14, 5, ink); Ring(hand - side * 10, 14, 3, color); Line(hand - side * 19, hand, 5, gold); }
            if (k == 6) Line(hand, tip + d * 10 - side * 4, 3, ivory);
            if (k == 7) { Ring(hand, 10, 6, color); Line(hand - d * 6, hand + d * 12, 8, gold); }
            if (k == 8 || k == 11)
            {
                var head = tip - d * 4;
                Line(head, head + side * 18, 7, color);
                Line(head + side * 18, head + side * 26 - d * (k == 11 ? 22 : 6), 4, ivory);
                if (k == 8) Line(head - side * 12, head + side * 12, 9, ivory);
            }
            if (k == 9) for (int j = 1; j < 7; j++) Ring(Vector2.Lerp(hand, tip, j / 7f), 4, 2, color);
            if (k == 10) { Ring(hand, 9, 3, gold); Line(hand, tip + d * 12, 2, ivory); }
            if (k == 12) { Ring(tip, 13, 4, color); Ring(tip, 6, 2, gold); }
            if (k == 13)
            {
                for (int i = -3; i <= 3; i++) Line(tip, tip + side * (9 * i) - d * (7 + Mathf.Abs(i) * 3), 4, color);
            }
            if (k == 14) { Line(tip, tip + side * 28, 9, color); Line(tip - d * 7, tip - d * 7 + side * 19, 5, gold); }
            if (k == 15) for (int i = -2; i <= 2; i++) Line(hand + side * i * 4, tip + side * i * 9, 3, color);
        }
        void ForgeWorld(Fighter f, Vector2 p)
        {
            var b = f.Forge;
            if (b.Weapon == 32 && State.Tick % 60 < 12) Glint(p + Vector2.up * 74, gold, 13);
            if (b.AnchorLife > 0)
            {
                var a = ScreenPoint(b.Anchor); Ring(a, 51 * zoom, 3, Fade(mint, .55f), .75f);
                Line(a, a + Vector2.up * 54, 4, gold); Line(a + Vector2.up * 49, a + new Vector2(24, -45), 9, mint);
            }
            if (b.Echo > 0) SpriteAt(0, 0, ScreenPoint(b.AfterImage), HeightAt(b.AfterImage, 57), false, Fade(mint, .52f));
            if (b.Weapon == 8) Ring(p, 21 * zoom, 3, Fade(gold, .15f + Mathf.Clamp01(b.Depth / 100f) * .8f), .52f);
        }
    }
}
