using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        readonly Color ink = new Color(.025f, .055f, .116f), panel = new Color(.044f, .104f, .163f, .97f),
            teal = new Color(.065f, .245f, .28f), mint = new Color(.39f, .97f, .86f), gold = new Color(1, .79f, .42f),
            ivory = new Color(.96f, .95f, .84f), muted = new Color(.61f, .76f, .79f), red = new Color(1, .32f, .29f);
        GUIStyle type;
        readonly string[] labels = { "右键", "E", "R", "被动 Ⅰ", "被动 Ⅱ" };
        static Color Fade(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }
        void Box(float x, float y, float width, float height, Color c)
        {
            if (layoutOnly || width <= 0 || height <= 0) return;
            GUI.color = c; GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture); GUI.color = Color.white;
        }
        void Bar(float x, float y, float width, float height, float t, Color c)
        {
            Box(x, y, width, height, ink); Box(x + 2, y + 2, (width - 4) * Mathf.Clamp01(t), height - 4, c);
        }
        void Panel(float x, float y, float width, float height, Color edge)
        {
            Box(x, y, width, height, edge); Box(x + 2, y + 2, width - 4, height - 4, panel);
            Box(x + 8, y + 8, 5, 5, edge); Box(x + width - 13, y + height - 13, 5, 5, edge);
        }
        void Text(string value, float x, float y, float width, float height, int size, Color c, bool left = false)
        {
            if (layoutOnly) return;
            if (type == null) type = new GUIStyle { font = font, wordWrap = true, clipping = TextClipping.Clip };
            type.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            type.fontSize = size; type.normal.textColor = c;
            GUI.Label(new Rect(x, y, width, height), value, type);
        }
        void FloatText(string value, float x, float y, Color color, int size)
        {
            Text(value, x - 149, y - 27, 300, 60, size, Fade(ink, color.a)); Text(value, x - 150, y - 30, 300, 60, size, color);
        }
        bool Button(string title, float x, float y, float width, float height, Action click, bool selected = false, int size = 20)
        {
            var area = new Rect(x, y, width, height);
            bool hot = area.Contains(pointer) && click != null;
            if (click != null) buttons.Add((area, click));
            Box(x, y, width, height, selected ? mint : hot ? gold : teal);
            Box(x + 1, y + 1, width - 2, height - 2, selected ? mint : hot ? teal : ink);
            Text(title, x, y, width, height, size, selected ? ink : click == null ? muted : ivory);
            return hot;
        }
        static string StatSuffix(int i) => i == 3 ? " 颗" : i == 4 ? "%/秒" : i == 2 ? "%/击" : i == 1 || i >= 7 ? "%" : "";
        readonly int[] setupPages = new int[3];
        void Setup()
        {
            GUI.DrawTexture(new Rect(0, 0, w, h), room, ScaleMode.ScaleAndCrop);
            Box(0, 0, w, h, Fade(ink, .76f));
            float x = (w - 1310) / 2, y = (h - 752) / 2;
            Text("月 泉 神 殿    /    兵 刃 大 师", x, y, 810, 55, 34, ivory, true);
            Button("取消更改  Esc", x + 1110, y + 6, 200, 41, menu.CancelSetup);
            int free = Blades.Budget;
            foreach (var n in points) free -= n;
            Panel(x, y + 78, 480, 580, teal);
            Text("初始属性", x + 25, y + 91, 180, 44, 25, gold, true);
            Text("可用点数   " + free + " / 30", x + 249, y + 91, 210, 44, 20, mint);
            for (int i = 0; i < 9; i++)
            {
                int index = i; float row = y + 147 + i * 49;
                Text(Blades.Stats[i], x + 26, row, 121, 38, 20, ivory, true);
                string suffix = StatSuffix(i);
                Text(Blades.Value(i, points[i]).ToString("0.##") + suffix, x + 146, row, 90, 38, 20, mint);
                if (i >= 7) { Text("仅稀有奖励", x + 240, row, 210, 38, 18, gold); continue; }
                Button("−", x + 264, row, 40, 38, points[i] > 0 ? () => points[index]-- : (Action)null);
                Text(points[i].ToString(), x + 304, row, 80, 38, 22, gold);
                Button("+", x + 384, row, 40, 38, free > 0 && points[i] < 10 ? () => points[index]++ : (Action)null);
            }
            Button("清空", x + 25, y + 598, 120, 41, () => Array.Clear(points, 0, 9));
            Button("均衡", x + 161, y + 598, 130, 41, () => points = (int[])Blades.Balanced.Clone());
            Button("强攻", x + 307, y + 598, 144, 41, () => points = new[] { 10, 10, 4, 0, 0, 2, 4, 0, 0 });
            if (forgeMode) { ForgeSetup(x, y, free); return; }
            float col = x + 505;
            Panel(col, y + 78, 805, 580, teal);
            Skill inspect = Skill.None;
            for (int group = 0; group < 3; group++)
            {
                float row = y + (group == 0 ? 94 : group == 1 ? 203 : 365);
                var current = group == 0 ? weapon : group == 1 ? active : passive;
                Text(group == 0 ? "武器   /   右键" : group == 1 ? "初始主动   /   E" : "初始被动", col + 25, row, 350, 36, 21, gold, true);
                var kind = group == 0 ? SkillKind.Weapon : group == 1 ? SkillKind.Active : SkillKind.Passive;
                var options = SkillCatalog.Starters(kind);
                int columns = group == 1 ? 6 : 5;
                int pageSize = columns * (group == 0 ? 1 : 2);
                int pages = (options.Count + pageSize - 1) / pageSize;
                int page = setupPages[group];
                if (pages > 1)
                {
                    int index = group;
                    Button("‹", col + 604, row, 43, 36, () => setupPages[index] = (page + pages - 1) % pages);
                    Text((page + 1) + "/" + pages, col + 649, row, 80, 36, 18, ivory);
                    Button("›", col + 730, row, 43, 36, () => setupPages[index] = (page + 1) % pages);
                }
                int count = Math.Min(pageSize, options.Count - page * pageSize);
                for (int i = 0; i < count; i++)
                {
                    var id = options[page * pageSize + i];
                    float cell = 760f / columns;
                    if (Button(Blades.Name(id), col + 25 + (i % columns) * cell, row + 42 + i / columns * 52, cell - 8, 44,
                        () => { if (Blades.Weapon(id)) weapon = id; else if (Blades.Active(id)) active = id; else passive = id; }, current == id, 19)) inspect = id;
                }
            }
            if (inspect == Skill.None) inspect = weapon;
            Box(col + 23, y + 531, 757, 1, teal);
            Text(Blades.Name(inspect) + (SkillCatalog.Get(inspect).Cooldown > 0 ? "    ·    冷却 " + SkillCatalog.Get(inspect).Cooldown + " 秒" : ""), col + 25, y + 540, 730, 34, 20, mint, true);
            if (Blades.Weapon(inspect))
            {
                var profile = WeaponProfile.Of(inspect);
                Text($"{profile.Family}   ·   首击 {profile.Damage:P0}   ·   间隔 {profile.Period:0.00} 秒", col + 320, y + 540, 450, 34, 18, gold);
            }
            string desc = SkillCatalog.Get(inspect).Description;
            if (Blades.Weapon(inspect)) desc = "左键    " + WeaponProfile.Chain(inspect) + "    ·    技能或闪避取消前后摇\n" + desc;
            Text(desc, col + 25, y + 573, 750, 68, 18, ivory, true);
            Text("WASD 移动     鼠标瞄准     左键连斩     右键武器技     空格闪避     E / R 主动技", x, y + 684, 960, 36, 20, ivory, true);
            Text("清场后到中央祭坛按 F。普通关疗伤或领奖，每三关逛集市，第 5、10、15、19 关选技能或武器。", x, y + 718, 960, 34, 17, muted, true);
            Button(free == 0 ? "进入神殿   →" : "还需分配 " + free + " 点", x + 1000, y + 680, 310, 66, free == 0 ? menu.StartTrial : (Action)null, free == 0, 25);
        }
        void Hud()
        {
            var f = Self;
            Hearts(f);
            string buffs = (f.RallyTime > 0 ? "振军 " : "") + (f.ReprisalReady ? "回身 " : "") + (f.FocusTime > 0 && f.Stack(Blessing.Focus) > 0 ? "共鸣 " : "") + (f.Waves > 0 ? "剑气 " : "") + (f.Hunt > 0 ? "追血 " : "") + (f.Thunder > 0 ? "雷衣 " : "") + (f.Scale > 0 ? "逆鳞 " : "") + (f.ReadyStrike ? "锋回 " : "") + (f.Fury >= 100 ? "战意已满" : "");
            if (buffs.Length > 0) FloatText(buffs, 179, f.Forge == null ? 159 : 190, gold, 20);
            string wave = State.Room == BladeSession.LastRoom ? "首领战" : State.WaveDelay > 0 ? "下一波  " + (State.WaveDelay / 60f).ToString("0.0") + " 秒" : "第 " + State.Wave + " / " + BladeSession.WaveCount(State.Room) + " 波    敌人 " + State.Enemies.Length;
            Panel(w / 2 - 185, 19, 370, 53, teal);
            Text("第 " + State.Room + " / " + BladeSession.LastRoom + " 关    ·    " + wave, w / 2 - 181, 20, 362, 50, 20, State.WaveDelay > 0 ? gold : ivory);
            Box(w - 271, 23, 248, 42, panel);
            Text(padMode ? "View  全图     Menu  暂停" : "M  全图     Esc  暂停", w - 271, 23, 248, 42, 17, muted);
            if (f.Forge?.Weave != null && !remote && !paused) WeaveHud(f.Forge);
            if (Mode == Phase.Cleared)
            {
                bool near = (f.Pos - Court.Shrine).Length <= Court.Reach;
                string reward = f.Forge?.Loom != null ? "编织强化三选一" : f.Forge != null ? "战士强化三选一" : BladeSession.SkillRoom(State.Room) ? "技能或武器" : "疗伤或随机奖励";
                Panel(w / 2 - 267, h - 100, 534, 72, gold);
                Text((near ? (padMode ? "[ A ]  激活祭坛" : "[ F ]  激活祭坛") : "前往中央祭坛") + "     ·     " + reward, w / 2 - 265, h - 99, 530, 69, 23, near ? mint : ivory);
                return;
            }
            if (!remote && waitingForFirstMove && !paused)
            {
                Panel(w / 2 - 316, h - 178, 632, 68, teal);
                Text(padMode ? "左摇杆移动   右摇杆瞄准   RT 攻击   LT 主动   LB 闪避" : "WASD 移动   ·   左键攻击   ·   右键主动   ·   空格闪避", w / 2 - 305, h - 173, 610, 56, 21, ivory);
            }
            // Leave room for the local charge meter at the southern edge of the court.
            bool raise = Mathf.Abs(localFoot.x - w / 2) < 336 && localFoot.y + 52 > h - 94;
            float row = raise ? 170 : h;
            if (f.Forge != null) { ForgeHud(f, row); return; }
            for (int i = 0; i < 3; i++)
            {
                float x = w / 2 - 278 + i * 188; var id = f.Slots[i];
                bool recast = id == Skill.Shadow && f.Return > 0 || id == Skill.Parry && f.Counter > 0 || id == Skill.Scale && f.Scale > 0;
                float cd = f.Cd[i];
                var tint = recast ? gold : cd > 0 ? muted : mint;
                Panel(x, row - 91, 180, 73, recast ? gold : teal);
                Text(labels[i] + "   " + (recast ? "再按" : cd > 0 ? cd.ToString("0.0") + " s" : ""), x, row - 87, 180, 27, 17, tint);
                Text(Blades.Name(id) + (i > 0 && id != Skill.None ? "  " + f.Rank(id) : ""), x, row - 61, 180, 35, 20, ivory);
            }
        }
        void PauseScreen()
        {
            if (Self.Forge != null) { ForgePause(); return; }
            float x = w / 2 - 532, y = h / 2 - 331;
            Box(0, 0, w, h, Fade(ink, .77f)); Panel(x, y, 1064, 662, teal);
            Text("当前配装    ·    " + Self.Gold + " 金    ·    暴击 " + Self.StatValue(Stat.Crit) + "%    /    暴伤 " + Self.StatValue(Stat.Multiplier) + "%", x, y + 22, 1064, 50, 30, gold);
            for (int i = 0; i < 5; i++)
            {
                var id = Self.Slots[i]; float row = y + 85 + i * 82;
                Text(labels[i] + "   " + Blades.Name(id) + (Self.Rank(id) > 0 ? "  Lv." + Self.Rank(id) : ""), x + 34, row, 286, 74, 20, mint, true);
                Text(SkillCatalog.Get(id).Description, x + 327, row, 690, 74, 18, ivory, true);
            }
            string list = "";
            for (int i = 0; i < Self.Boons.Length; i++) if (Self.Boons[i] > 0) list += Blessings.Names[i] + " " + Self.Boons[i] + "    ";
            Text(list == "" ? "防御蓄满抵挡半颗心，恢复蓄满回复半颗心。每三关逛集市，战意满值强化武器技。" : "赐福    " + list, x + 35, y + 493, 994, 61, 17, muted);
            if (!remote) Button("重新配装", x + 411, y + 564, 242, 61, menu.ResetBuild);
            Button("继续战斗", x + 734, y + 564, 242, 61, () => paused = false, true);
        }
        void LootIcon(Loot loot, float x, float y, Color tone)
        {
            var p = new Vector2(x, y);
            if (loot == Loot.Coins)
            {
                for (int i = 2; i >= 0; i--)
                {
                    var q = p + Vector2.up * (i * 8 - 7);
                    Ring(q, 26, 11, ink, .59f);
                    Ring(q, 21, 13, tone, .59f);
                    Ring(q, 12, 13, teal, .59f);
                    Box(q.x - 6, q.y - 4, 12, 8, gold);
                }
            }
            else
            {
                int count = loot == Loot.SkillDraft ? 3 : 1;
                for (int i = 0; i < count; i++)
                {
                    float dx = x + (i - (count - 1) * .5f) * 18;
                    float dy = y + (i == 1 ? -5 : 2);
                    if (count == 3) Panel(dx - 16, dy - 24, 32, 48, tone);
                    float r = count == 1 ? 23 : 9;
                    for (int j = 0; j < 4; j++) Line(new Vector2(dx, dy) + Rotate(Vector2.up, j * Mathf.PI / 2) * r, new Vector2(dx, dy) + Rotate(Vector2.up, (j + 1) * Mathf.PI / 2) * r, 4, tone);
                    Box(dx - 3, dy - 3, 6, 6, ivory);
                }
            }
        }
        void Fork(float cx, float cy)
        {
            bool full = Self.Hp >= Self.HpMax;
            bool coins = Self.Prize == Loot.Coins;
            bool skill = Self.Prize == Loot.SkillDraft;
            Color tint = coins ? gold : skill ? new Color(.79f, .72f, 1) : mint;
            string title = coins ? Self.BonusGold + " 枚金币" : skill ? "额外技能选择" : Blessings.Names[(int)Self.Choices[0]];
            string desc = coins ? "存入钱袋，带到集市购买祝福或强化配装。" : skill ? "从技能和武器中三选一，可强化已装备技能。" : Blessings.Effects[(int)Self.Choices[0]];
            Text("月 泉 祭 坛", cx - 420, cy - 286, 840, 63, 36, ivory);
            Text("第 " + State.Room + " 关清理完毕    ·    已收入 10 金    ·    持有 " + Self.Gold + " 金", cx - 450, cy - 226, 900, 40, 19, gold);
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                float x = cx - 428 + i * 440;
                var area = new Rect(x, cy - 149, 416, 332);
                bool hot = area.Contains(pointer);
                Color tone = i == 0 ? mint : tint;
                buttons.Add((area, () => menu.Pick(index)));
                Panel(x, cy - 149, 416, 332, hot ? ivory : tone);
                Box(x + 150, cy - 149, 116, 5, tone);
                if (layoutOnly) continue;
                if (i == 0)
                {
                    if (full) HeartRow(x + 187, cy - 111, 1, 1, 42, true);
                    else HeartRow(x + 165, cy - 111, 2, 2, 41);
                }
                else LootIcon(Self.Prize, x + 208, cy - 90, tint);
                Text(i == 0 ? (full ? "月华护盾" : "饮泉疗伤") : title, x, cy - 53, 416, 49, 29, tone);
                Text(i == 0 ? (full ? "生命已满，下一关开始时获得 1 颗护盾心，持续 12 秒。" : "恢复 2 颗心\n当前生命 " + Self.Hp + "  /  " + Self.HpMax) : desc, x + 40, cy + 1, 336, 91, 20, ivory);
                Box(x + 31, cy + 107, 354, 51, hot ? tone : ink);
                Text((padMode ? (hot ? "[ A ]  " : "") : "[ " + (i + 1) + " ]  ") + (i == 0 ? (full ? "获得护盾" : "恢复生命") : "领取奖励"), x, cy + 107, 416, 51, 20, hot ? ink : tone);
            }
            Text(State.Room >= BladeSession.LastRoom - 1 ? "选择后进入最终战" : State.Room % 3 == 0 ? "选择后进入月泉集市" : "下一次集市在第 " + (State.Room / 3 * 3 + 3) + " 关结束后", cx - 375, cy + 202, 750, 38, 19, muted);
            Button("跳过   X", cx - 103, cy + 259, 206, 46, menu.Skip);
        }
        void Shop(float cx, float cy)
        {
            ShopButton(cx + 302, cy - 359);
            Text("月 泉 集 市", cx - 400, cy - 366, 800, 60, 34, ivory);
            Text("钱袋   " + Self.Gold + " 金     ·     暴击率 " + Self.StatValue(Stat.Crit) + "%     ·     暴击伤害 " + Self.StatValue(Stat.Multiplier) + "%", cx - 470, cy - 307, 940, 37, 20, gold);
            for (int i = 0; i < Self.Choices.Length; i++)
            {
                int index = i;
                var b = Self.Choices[i]; bool rare = Blessings.Rare(b);
                int price = BladeSession.Cost(b);
                float x = cx - 502 + i * 340;
                bool sold = (Self.Sold & (1 << i)) != 0;
                var tone = sold ? muted : rare ? gold : mint;
                Panel(x, cy - 247, 324, 278, tone);
                Box(x + 2, cy - 245, 320, 42, Fade(tone, .1f));
                Text((rare ? "稀有" : "祝福") + "    ·    " + (Self.Stack(b) == 0 ? "新获得" : "已持有 " + Self.Stack(b) + " 级"), x, cy - 243, 324, 38, 17, tone);
                Text(Blessings.Names[(int)b], x, cy - 195, 324, 45, 28, ivory);
                Text(Blessings.Effects[(int)b], x + 26, cy - 150, 272, 102, 19, muted);
                Button(sold ? "已售出" : (padMode ? "购买    " : "[ " + (i + 1) + " ]    ") + price + " 金" + (Self.Gold < price ? "   ·   不足" : ""), x + 27, cy - 36, 270, 46, sold || Self.Gold < price ? null : (Action)(() => menu.Pick(index)), false, 18);
            }
            if (Self.Choices.Length == 0) Text("本阶段祝福已收集完毕", cx - 300, cy - 140, 600, 42, 25, mint);
            if (Self.Forge?.Loom != null) ForgeSmith(cx, cy);
            else
            {
                int cap = Self.Forge != null ? Math.Min(3, BladeSession.RankCap(State.Room)) : BladeSession.RankCap(State.Room);
                Text("指定修炼     /     每次集市限 1 次    ·    当前技能上限 " + cap + " 级", cx - 450, cy + 55, 900, 45, 21, ivory);
                for (int i = 1; i <= (Self.Forge == null ? 4 : 2); i++)
                {
                    int slot = i; var id = Self.Slots[i]; int rank = Self.Forge == null ? Self.Rank(id) : i == 1 ? Self.Forge.Level : Self.Forge.StepLevel;
                    float x = cx - (Self.Forge == null ? 502 : 249) + (i - 1) * 254;
                    int cost = BladeSession.Tuition(rank);
                    bool allowed = rank > 0 && rank < cap && !Self.Trained && Self.Gold >= cost;
                    Text((Self.Forge == null ? Blades.Name(id) : Self.Forge.Card(i).Name) + (rank > 0 ? "   Lv." + rank : ""), x, cy + 107, 244, 41, 19, muted);
                    string title = rank == 0 ? "未装备" : Self.Trained ? "已修炼" : rank >= cap ? "已达阶段上限" : "升一级   " + cost + " 金";
                    Button(title, x, cy + 155, 242, 48, allowed ? (Action)(() => menu.Pick(slot + 2)) : null, false, 18);
                }
            }
            Button(Self.Refreshed ? "已刷新" : padMode ? "[ Y ]  刷新   10 金" : "[ R ]  刷新   10 金", cx - 314, cy + 257, 287, 57, Self.Refreshed || Self.Gold < BladeSession.RefreshCost ? null : (Action)(() => menu.Pick(7)));
            Button("[ X ]  进入下一关", cx + 27, cy + 257, 287, 57, menu.Skip, true);
        }
        void Rewards()
        {
            if (Self.Chosen)
            {
                Box(0, 0, w, h, Fade(ink, .65f));
                Text("已选择，等待队友完成", w / 2 - 320, h / 2 - 40, 640, 80, 32, gold);
                return;
            }
            Box(0, 0, w, h, Fade(ink, .76f)); float cx = w / 2, cy = h / 2;
            if (Self.Page == RewardPage.Fork) { Fork(cx, cy); return; }
            if (Self.Page == RewardPage.Shop) { Shop(cx, cy); return; }
            if (Self.Forge != null) { ForgeChoice(cx, cy); return; }
            Text("第 " + State.Room + " 关    /    技能与武器    ·    上限 " + BladeSession.RankCap(State.Room) + " 级", cx - 475, cy - 294, 950, 65, 34, ivory);
            for (int i = 0; i < 3; i++)
            {
                int index = i; float x = cx - 495 + i * 335;
                var card = Self.Offers[i]; var id = card.Id;
                var rect = new Rect(x, cy - 191, 320, 363);
                bool hot = replacing == i || replacing < 0 && rect.Contains(pointer);
                if (replacing < 0) buttons.Add((rect, () => menu.Pick(index)));
                bool item = Blades.Weapon(id);
                var tone = item ? gold : Blades.Active(id) ? mint : new Color(.8f, .71f, 1);
                Panel(x, cy - 191, 320, 363, hot ? ivory : tone);
                Box(x + 115, cy - 191, 90, 5, tone);
                string cat = item ? WeaponProfile.Of(id).Family + "  ·  " + WeaponProfile.Of(id).Damage.ToString("P0") + "  /  " + WeaponProfile.Of(id).Period.ToString("0.00") + " 秒" : Blades.Active(id) ? "主动技能" : "被动技能";
                if (Self.Rank(id) > 0) cat = "已装备  ·  升级";
                Text(cat, x, cy - 166, 320, 36, 19, tone);
                Text(Blades.Name(id), x, cy - 121, 320, 51, 30, ivory);
                string rank = item ? "替换 " + Blades.Name(Self.Slots[0]) : Self.Rank(id) > 0 ? "Lv." + Self.Rank(id) + "  →  Lv." + card.Rank : "新技能  Lv." + card.Rank;
                Text(rank, x, cy - 61, 320, 37, 20, tone);
                Text((item ? WeaponProfile.Chain(id) + "\n" : "") + SkillCatalog.Get(id).Description, x + 24, cy - 17, 272, 118, item ? 17 : 19, ivory);
                Text("[ " + (index + 1) + " ]   " + (BladeSession.SlotFor(Self, id) < 0 ? "选择替换槽" : "选择"), x, cy + 108, 320, 41, 19, hot ? gold : muted);
            }
            if (replacing >= 0)
            {
                int start = Blades.Active(Self.Offers[replacing].Id) ? 1 : 3;
                for (int k = 0; k < 2; k++)
                {
                    int slot = start + k;
                    Button("[" + (k + 1) + "]  替换 " + labels[slot] + "  " + Blades.Name(Self.Slots[slot]) + " Lv." + Self.Rank(Self.Slots[slot]), cx - 445 + k * 350, cy + 209, 337, 57, () => menu.Pick(replacing, slot));
                }
                Button("取消  Esc", cx + 257, cy + 209, 187, 57, () => replacing = -1);
            }
            else
            {
                Button("跳过本次选择   X", cx - 136, cy + 277, 272, 51, menu.Skip);
                string slots = "";
                for (int i = 1; i < 5; i++) slots += labels[i] + "  " + Blades.Name(Self.Slots[i]) + "     ";
                Text(slots, cx - 615, cy + 203, 1230, 56, 19, ivory);
            }
        }
        void End()
        {
            Box(0, 0, w, h, Fade(ink, .75f)); float x = w / 2, y = h / 2;
            Panel(x - 416, y - 180, 832, 360, gold);
            Text(Mode == Phase.Won ? "月泉已澄    /    试炼完成" : "试炼未竟", x - 410, y - 146, 820, 72, 37, gold);
            Text("第 " + State.Room + " 关     ·     击败 " + Self.Kills + " 名守卫     ·     战斗 " + State.Tick / 60 + " 秒", x - 410, y - 53, 820, 58, 22, ivory);
            if (!remote) Button("再战一次", x - 142, y + 63, 284, 65, menu.ResetBuild, true);
        }
    }
}
