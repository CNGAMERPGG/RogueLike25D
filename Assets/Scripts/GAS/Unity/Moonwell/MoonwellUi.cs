using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    public sealed partial class MoonwellGame
    {
        readonly Color ink = new Color(.025f, .055f, .116f), panel = new Color(.044f, .104f, .163f, .97f),
            teal = new Color(.065f, .245f, .28f), mint = new Color(.39f, .97f, .86f), gold = new Color(1, .79f, .42f),
            ivory = new Color(.96f, .95f, .84f), muted = new Color(.61f, .76f, .79f), red = new Color(1, .32f, .29f);
        GUIStyle type;
        readonly string[] labels = { "右键", "E", "R", "被动 Ⅰ", "被动 Ⅱ" };
        static Color Fade(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }
        static void Box(float x, float y, float width, float height, Color c)
        {
            if (width <= 0 || height <= 0) return;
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
        void Setup()
        {
            GUI.DrawTexture(new Rect(0, 0, w, h), room, ScaleMode.ScaleAndCrop);
            Box(0, 0, w, h, Fade(ink, .76f));
            float x = (w - 1310) / 2, y = (h - 752) / 2;
            Text("月 泉 神 殿    /    兵 刃 大 师", x, y, 810, 55, 34, ivory, true);
            Button("返回模式选择", x + 1120, y + 6, 190, 41, Exit);
            int free = Blades.Budget;
            foreach (var n in points) free -= n;
            Panel(x, y + 78, 480, 580, teal);
            Text("初始属性", x + 25, y + 91, 180, 44, 25, gold, true);
            Text("可用点数   " + free + " / 30", x + 249, y + 91, 210, 44, 20, mint);
            for (int i = 0; i < 9; i++)
            {
                int index = i; float row = y + 147 + i * 49;
                Text(Blades.Stats[i], x + 26, row, 121, 38, 20, ivory, true);
                string suffix = i == 1 || i >= 7 ? "%" : "";
                Text(Blades.Value(i, points[i]).ToString("0.##") + suffix, x + 146, row, 90, 38, 20, mint);
                Button("−", x + 264, row, 40, 38, points[i] > 0 ? () => points[index]-- : (Action)null);
                Text(points[i].ToString(), x + 304, row, 80, 38, 22, gold);
                Button("+", x + 384, row, 40, 38, free > 0 && points[i] < 10 ? () => points[index]++ : (Action)null);
            }
            Button("清空", x + 25, y + 598, 120, 41, () => Array.Clear(points, 0, 9));
            Button("均衡", x + 161, y + 598, 130, 41, () => points = (int[])Blades.Balanced.Clone());
            Button("强攻", x + 307, y + 598, 144, 41, () => points = new[] { 10, 8, 4, 4, 0, 0, 2, 2, 0 });
            float col = x + 505;
            Panel(col, y + 78, 805, 580, teal);
            Skill inspect = Skill.None;
            for (int group = 0; group < 3; group++)
            {
                float row = y + (group == 0 ? 94 : group == 1 ? 203 : 365);
                var current = group == 0 ? weapon : group == 1 ? active : passive;
                Text(group == 0 ? "武器   /   右键" : group == 1 ? "初始主动   /   E" : "初始被动", col + 25, row, 350, 36, 21, gold, true);
                int count = group == 0 ? 4 : 10;
                for (int i = 0; i < count; i++)
                {
                    var id = (Skill)((group == 0 ? 21 : group == 1 ? 1 : 11) + i);
                    float cell = group == 0 ? 190 : 152;
                    if (Button(Blades.Name(id), col + 25 + (i % 5) * cell, row + 42 + i / 5 * 52, cell - 8, 44,
                        () => { if (Blades.Weapon(id)) weapon = id; else if (Blades.Active(id)) active = id; else passive = id; }, current == id, 19)) inspect = id;
                }
            }
            if (inspect == Skill.None) inspect = weapon;
            Box(col + 23, y + 531, 757, 1, teal);
            Text(Blades.Name(inspect) + (Blades.Cooldown[(int)inspect] > 0 ? "    ·    冷却 " + Blades.Cooldown[(int)inspect] + " 秒" : ""), col + 25, y + 540, 730, 34, 20, mint, true);
            Text(Blades.Descriptions[(int)inspect], col + 25, y + 573, 746, 66, 19, ivory, true);
            Text("WASD 移动     鼠标瞄准     左键连斩     右键武器技     空格闪避     E / R 主动技", x, y + 684, 960, 36, 20, ivory, true);
            Text("清场后到中央祭坛按 F。普通关分配属性，每五关选技能或武器。", x, y + 718, 960, 34, 17, muted, true);
            Button(free == 0 ? "进入神殿   →" : "还需分配 " + free + " 点", x + 1000, y + 680, 310, 66, free == 0 ? StartTrial : (Action)null, free == 0, 25);
        }
        void Hud()
        {
            var f = Self;
            Panel(22, 19, 350, 95, teal);
            Text("兵刃大师", 38, 26, 140, 31, 20, gold, true);
            Text(Mathf.CeilToInt(f.Hp) + " / " + f.HpMax + (f.Shield > 0 ? "  +" + (int)f.Shield : ""), 176, 26, 177, 31, 19, ivory);
            Bar(37, 60, 317, 17, f.Hp / f.HpMax, mint);
            Bar(37, 83, 317, 10, f.Fury / 100, gold);
            string buffs = (f.Waves > 0 ? "剑气 " : "") + (f.Hunt > 0 ? "追血 " : "") + (f.Thunder > 0 ? "雷衣 " : "") + (f.Scale > 0 ? "逆鳞 " : "") + (f.ReadyStrike ? "锋回 " : "") + (f.Fury >= 100 ? "战意已满" : "");
            if (buffs.Length > 0) FloatText(buffs, 174, 140, gold, 20);
            Panel(w / 2 - 152, 19, 304, 53, teal);
            Text("第 " + State.Room + " / " + BladeSession.LastRoom + " 关     ·     敌人 " + State.Enemies.Length, w / 2 - 149, 20, 298, 50, 21, ivory);
            Box(w - 271, 23, 248, 42, panel);
            Text("M  全图    /    Esc  暂停配装", w - 271, 23, 248, 42, 17, muted);
            if (Mode == Phase.Cleared)
            {
                bool near = (f.Pos - Court.Shrine).Length <= Court.Reach;
                string reward = BladeSession.SkillRoom(State.Room) ? "技能或武器" : "基础属性 +2";
                Panel(w / 2 - 267, h - 100, 534, 72, gold);
                Text((near ? "[ F ]  激活祭坛" : "前往中央祭坛") + "     ·     " + reward, w / 2 - 265, h - 99, 530, 69, 23, near ? mint : ivory);
                return;
            }
            if (waitingForFirstMove && !paused)
            {
                Panel(w / 2 - 316, h - 178, 632, 68, teal);
                Text("WASD 移动即开战", w / 2 - 303, h - 173, 263, 56, 21, ivory);
                Button("[ P ]  初始加点与配装  ·  30 点", w / 2 - 24, h - 168, 325, 47, ResetBuild, true, 19);
            }
            for (int i = 0; i < 4; i++)
            {
                float x = w / 2 - 374 + i * 188; var id = i < 3 ? f.Slots[i] : Skill.None;
                bool recast = id == Skill.Shadow && f.Return > 0 || id == Skill.Parry && f.Counter > 0 || id == Skill.Scale && f.Scale > 0;
                float cd = i == 3 ? f.Cd[4] : f.Cd[i];
                var tint = recast ? gold : cd > 0 ? muted : mint;
                Panel(x, h - 91, 180, 73, recast ? gold : teal);
                Text((i == 3 ? "空格" : labels[i]) + "   " + (recast ? "再按" : cd > 0 ? cd.ToString("0.0") + " s" : ""), x, h - 87, 180, 27, 17, tint);
                Text(i == 3 ? "闪避" : Blades.Name(id) + (i > 0 && id != Skill.None ? "  " + f.Rank(id) : ""), x, h - 61, 180, 35, 20, ivory);
            }
        }
        void PauseScreen()
        {
            float x = w / 2 - 532, y = h / 2 - 331;
            Box(0, 0, w, h, Fade(ink, .77f)); Panel(x, y, 1064, 662, teal);
            Text("已暂停    /    当前配装", x, y + 22, 1064, 50, 30, gold);
            for (int i = 0; i < 5; i++)
            {
                var id = Self.Slots[i]; float row = y + 85 + i * 82;
                Text(labels[i] + "   " + Blades.Name(id) + (Self.Rank(id) > 0 ? "  Lv." + Self.Rank(id) : ""), x + 34, row, 286, 74, 20, mint, true);
                Text(Blades.Descriptions[(int)id], x + 327, row, 690, 74, 18, ivory, true);
            }
            Text("命中积攒战意，满值强化下一次武器技。每关结束回复生命，重置技能冷却。", x, y + 501, 1064, 38, 19, muted);
            Button("返回模式选择", x + 88, y + 564, 242, 61, Exit);
            Button("重新配装", x + 411, y + 564, 242, 61, ResetBuild);
            Button("继续战斗", x + 734, y + 564, 242, 61, () => paused = false, true);
        }
        void AttributeReward(float cx, float cy)
        {
            int free = BladeSession.StatReward;
            foreach (int point in growth) free -= point;
            Panel(cx - 350, cy - 343, 700, 686, teal);
            Text("第 " + State.Room + " 关    /    基础属性", cx - 330, cy - 326, 660, 51, 30, ivory);
            Text("剩余 " + free + " 点    ·    每项最多 " + BladeSession.StatCap + " 点", cx - 310, cy - 273, 620, 35, 19, gold);
            for (int i = 0; i < 9; i++)
            {
                int stat = i;
                float y = cy - 220 + i * 49;
                int total = Self.Points[i] + growth[i];
                string suffix = i == 1 || i == 7 || i == 8 ? "%" : "";
                string val = Self.Stats[i].ToString("0.##") + suffix;
                if (growth[i] > 0) val += "  →  " + Blades.Value(i, total).ToString("0.##") + suffix;
                Text(Blades.Stats[i], cx - 306, y, 150, 39, 20, ivory, true);
                Text(val, cx - 165, y, 240, 39, 20, growth[i] > 0 ? mint : muted);
                Button("−", cx + 109, y, 48, 39, growth[i] > 0 ? () => growth[stat]-- : (Action)null);
                Text(total.ToString(), cx + 159, y, 91, 39, 20, gold);
                Button("+", cx + 254, y, 48, 39, free > 0 && total < BladeSession.StatCap ? () => growth[stat]++ : (Action)null);
            }
            Button("跳过  X", cx - 299, cy + 251, 188, 56, Skip);
            Button(free == 0 ? "确认加点，进入下一关" : "还需分配 " + free + " 点", cx - 88, cy + 251, 387, 56, free == 0 ? () => Spend(growth) : (Action)null, free == 0);
        }
        void Rewards()
        {
            Box(0, 0, w, h, Fade(ink, .76f)); float cx = w / 2, cy = h / 2;
            if (!BladeSession.SkillRoom(State.Room)) { AttributeReward(cx, cy); return; }
            Text("第 " + State.Room + " 关已清理    /    选择战利品", cx - 475, cy - 294, 950, 65, 34, ivory);
            for (int i = 0; i < 3; i++)
            {
                int index = i; float x = cx - 495 + i * 335;
                var card = Self.Offers[i]; var id = card.Id;
                var rect = new Rect(x, cy - 191, 320, 363);
                bool hot = replacing == i || replacing < 0 && rect.Contains(pointer);
                if (replacing < 0) buttons.Add((rect, () => Pick(index)));
                bool item = Blades.Weapon(id);
                var tone = item ? gold : Blades.Active(id) ? mint : new Color(.8f, .71f, 1);
                Panel(x, cy - 191, 320, 363, hot ? ivory : tone);
                Box(x + 115, cy - 191, 90, 5, tone);
                string cat = item ? "武器" : Blades.Active(id) ? "主动技能" : "被动技能";
                if (Self.Rank(id) > 0) cat = "已装备  ·  升级";
                Text(cat, x, cy - 166, 320, 36, 19, tone);
                Text(Blades.Name(id), x, cy - 121, 320, 51, 30, ivory);
                string rank = item ? "替换 " + Blades.Name(Self.Slots[0]) : Self.Rank(id) > 0 ? "Lv." + Self.Rank(id) + "  →  Lv." + card.Rank : "新技能  Lv." + card.Rank;
                Text(rank, x, cy - 61, 320, 37, 20, tone);
                Text(Blades.Descriptions[(int)id], x + 24, cy - 17, 272, 118, 19, ivory);
                Text("[ " + (index + 1) + " ]   " + (BladeSession.SlotFor(Self, id) < 0 ? "选择替换槽" : "选择"), x, cy + 108, 320, 41, 19, hot ? gold : muted);
            }
            if (replacing >= 0)
            {
                int start = Blades.Active(Self.Offers[replacing].Id) ? 1 : 3;
                for (int k = 0; k < 2; k++)
                {
                    int slot = start + k;
                    Button("[" + (k + 1) + "]  替换 " + labels[slot] + "  " + Blades.Name(Self.Slots[slot]) + " Lv." + Self.Rank(Self.Slots[slot]), cx - 445 + k * 350, cy + 209, 337, 57, () => Pick(replacing, slot));
                }
                Button("取消  Esc", cx + 257, cy + 209, 187, 57, () => replacing = -1);
            }
            else
            {
                Button("跳过本次选择   X", cx - 136, cy + 277, 272, 51, Skip);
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
            Button("返回模式选择", x - 368, y + 63, 224, 65, Exit);
            Button("重新配装", x - 112, y + 63, 224, 65, ResetBuild);
            Button("再战一次", x + 144, y + 63, 224, 65, StartTrial, true);
        }
    }
}
