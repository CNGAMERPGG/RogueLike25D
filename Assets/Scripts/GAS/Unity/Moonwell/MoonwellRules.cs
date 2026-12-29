using System;
using UnityEngine;
using RogueLike25D.Moonwell;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        internal Action<bool> toggleRules;
        internal bool rulesOpen;
        internal ForgeRule[] draftRules;
        int lane, picker;
        static readonly string[] LaneTitle = { "左键   ·   普攻", "右键   ·   主动", "空格   ·   闪避", "武器   ·   命中" };
        static readonly string[] LaneHint = {
            "每次普攻出手判断一次。触发时替换这一刀，右键仍可独立使用。",
            "手动释放右键时追加效果。按释放前的战意判断，自动施放不重复触发。",
            "手动闪避落地时判断。完美闪避可反击，不额外消耗闪避次数。",
            "一次普攻命中多个目标只判断一次，追加效果不会再次触发自身。"
        };

        internal void BeginRules(ForgeBuild build)
        {
            draftRules = (ForgeRule[])build.Flow.Rules.Clone();
            weaveTab = build.Weave != null;
            draftChain = (WeaveCard[])(build.Weave?.Cards ?? savedChain).Clone();
            chosen = 0;
            rulesOpen = true; lane = 0; picker = 0;
        }
        string Fallback(int i) => i == 0 ? "普通攻击" : i == 3 ? "武器伤害" : Self.Forge.Card(i).Name;
        string Outcome(int i, ForgeRule r) => i == 0 && r.Result != Bonus.Recovery ? r.Action : Fallback(i) + " + " + r.Action;
        void RuleHud(ForgeBuild b)
        {
            if (b.Weave != null) { WeaveHud(b.Weave); return; }
            Button("[ B ]   条件 Build", w - 271, 74, 248, 43, () => toggleRules(true), false, 18);
            var log = b.Flow; var left = log.Rules[0];
            if (left.Enabled)
            {
                int n = left.First.Kind == TestKind.Every ? left.First.Value : 0;
                string next = n > 0 ? "再 " + (n - log.Counts[0] % n) + " 刀" : left.First.ToString();
                string hint = log.Ready[0] > State.Tick ? ((log.Ready[0] - State.Tick) / 60f).ToString("0.0") + " 秒" : next;
                Box(w - 271, 119, 248, 34, panel);
                Text(hint + "   ·   " + left.Action, w - 270, 120, 246, 32, 16, mint);
            }
            if (log.Last >= 0 && State.Tick - log.LastTick < 55)
            {
                Box(w - 271, 155, 248, 34, panel);
                Text(LaneTitle[log.Last].Split(' ')[0] + "  →  " + log.Message, w - 270, 155, 246, 34, 17, gold);
            }
        }
        void RulePicker(float x, float y, ForgeRule r)
        {
            bool effects = picker == 3;
            var names = effects ? ForgeRule.Names : RuleTest.Names;
            Text(effects ? "选择触发效果" : "选择判断条件", x, y, 520, 50, 24, gold, true);
            Button("返回", x + 653, y + 4, 136, 43, () => picker = 0);
            string hint = effects ? ForgeRule.Effects[(int)r.Result] : "选择条件后，可在上一页用 − 和 + 调整数值。";
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                bool selected = effects ? (int)r.Result == i : (int)(picker == 1 ? r.First : r.Second).Kind == i;
                if (Button(names[i], x + i % 3 * 267, y + 73 + i / 3 * 77, 254, 63, () =>
                {
                    var rule = draftRules[lane];
                    if (effects) rule.Result = (Bonus)index;
                    else
                    {
                        var k = (TestKind)index;
                        int n = k == TestKind.Every ? 3 : k == TestKind.Crowd || k == TestKind.Wounded ? 2 : k == TestKind.Depth ? 5 : k == TestKind.Fury ? 40 : 1;
                        if (picker == 1) rule.First = new RuleTest(k, n); else rule.Second = new RuleTest(k, n);
                    }
                    rule.Enabled = true; draftRules[lane] = rule; picker = 0;
                }, selected, 20) && effects) hint = ForgeRule.Effects[i];
            }
            Text(hint, x + 4, y + 394, 786, 61, 19, muted, true);
        }
        void Adjust(bool second, int by)
        {
            var r = draftRules[lane]; var c = second ? r.Second : r.First;
            int step = c.Kind == TestKind.Fury ? 5 : c.Kind == TestKind.Depth && c.Value > 10 ? 5 : 1;
            c.Value = Mathf.Clamp(c.Value + by * step, RuleTest.Min(c.Kind), RuleTest.Max(c.Kind));
            if (second) r.Second = c; else r.First = c;
            draftRules[lane] = r;
        }
        void RuleRow(float x, float y, bool second, RuleTest c)
        {
            Button(c.ToString() + "    ›", x, y, 356, 50, () => picker = second ? 2 : 1, false, 20);
            if (RuleTest.Max(c.Kind) > 1)
            {
                Button("−", x + 365, y, 51, 50, () => Adjust(second, -1));
                Button("+", x + 425, y, 51, 50, () => Adjust(second, 1));
            }
        }
        void RulesBoard()
        {
            if (weaveTab) { WeaveBoard(); return; }
            float x = (w - 1296) / 2, y = (h - 748) / 2;
            var b = Self.Forge; var log = b.Flow;
            Box(0, 0, w, h, Fade(ink, .81f));
            Panel(x, y, 1296, 748, teal);
            Text("条件 Build", x + 32, y + 15, 342, 62, 34, ivory, true);
            Text("月泉神殿    /    战士    ·    " + b.Card(0).Name + "    /    战斗已暂停", x + 344, y + 22, 660, 47, 19, muted, true);
            Button("武技编织", x + 890, y + 24, 173, 44, () => weaveTab = true, false, 18);
            Button("恢复默认", x + 1083, y + 24, 177, 44, () => { draftRules = ForgeRule.Default(); picker = 0; }, false, 17);
            Box(x + 27, y + 88, 1242, 2, teal);
            for (int j = 0; j < 4; j++)
            {
                int i = j; var rule = draftRules[i]; float top = y + 112 + i * 123;
                bool on = lane == i;
                var rect = new Rect(x + 29, top, 372, 110);
                buttons.Add((rect, () => { lane = i; picker = 0; }));
                Box(rect.x, top, 372, 110, on ? mint : rect.Contains(pointer) ? gold : teal);
                Box(rect.x + 2, top + 2, 368, 106, on ? teal : ink);
                Text(LaneTitle[i], rect.x + 18, top + 5, 334, 31, 19, on ? mint : ivory, true);
                Text(rule.Enabled ? rule.When : "已关闭", rect.x + 18, top + 36, 337, 30, 15, muted, true);
                Text(rule.Enabled ? Outcome(i, rule) : Fallback(i), rect.x + 18, top + 67, 337, 33, 20, rule.Enabled ? gold : muted, true);
            }
            float col = x + 438, topY = y + 111;
            var r = draftRules[lane];
            if (picker != 0) RulePicker(col, topY, r);
            else
            {
                Text(LaneTitle[lane] + "    /    " + Fallback(lane), col, topY, 622, 45, 24, ivory, true);
                Button(r.Enabled ? "已启用" : "已关闭", col + 660, topY, 137, 43, () => draftRules[lane].Enabled = !r.Enabled, r.Enabled, 18);
                Text(LaneHint[lane], col, topY + 48, 810, 41, 17, muted, true);
                Text("如果", col, topY + 110, 90, 50, 20, mint, true);
                RuleRow(col + 91, topY + 110, false, r.First);
                Button(r.Join == 0 ? "＋ 组合条件" : r.Join == 1 ? "并且  →  或者" : "或者  →  移除", col + 596, topY + 110, 200, 50, () =>
                {
                    draftRules[lane].Join = (r.Join + 1) % 3;
                }, false, 17);
                if (r.Join != 0)
                {
                    Text(r.Join == 1 ? "并且" : "或者", col, topY + 171, 90, 50, 20, mint, true);
                    RuleRow(col + 91, topY + 171, true, r.Second);
                }
                else Text("满足条件才能触发。点条件或技能名可更换。", col + 91, topY + 174, 681, 45, 16, muted, true);
                Text("就用", col, topY + 237, 91, 51, 20, gold, true);
                Button(r.Action + "    ›", col + 91, topY + 237, 356, 51, () => picker = 3, true, 21);
                Text("独立冷却  " + r.Cooldown.ToString("0.##") + " 秒", col + 472, topY + 237, 318, 51, 18, gold, true);
                Text(ForgeRule.Effects[(int)r.Result], col + 91, topY + 290, 704, 45, 18, ivory, true);
                Text("最低深度", col, topY + 351, 155, 44, 18, mint, true);
                Button("−", col + 133, topY + 351, 46, 44, () => draftRules[lane].Gate = Math.Max(0, r.Gate - (r.Gate > 10 ? 5 : 1)));
                Text(r.Gate == 0 ? "不限" : r.Gate.ToString(), col + 185, topY + 351, 84, 44, 20, gold);
                Button("+", col + 273, topY + 351, 46, 44, () => draftRules[lane].Gate = Math.Min(100, r.Gate + (r.Gate >= 10 ? 5 : 1)));
                Text("第 N 次加 N 深度，普通条件加 1，每次不加。", col + 340, topY + 350, 463, 44, 16, muted, true);
                Box(col, topY + 412, 796, 65, ink);
                Text("否则    " + Fallback(lane) + "      ·      冷却中或深度不足时也走这条分支", col + 18, topY + 414, 762, 61, 18, ivory, true);
            }
            Box(x + 27, y + 612, 1242, 2, teal);
            string state = log.Last < 0 ? "左键可长按连击。自动闪避需要危险感知、改写入口和事件调用。" :
                "最近判定    " + LaneTitle[log.Last] + "    第 " + log.Shown + " 次    深度 " + log.Depth + "    →    " + log.Message;
            Text(state, x + 32, y + 625, 860, 43, 17, muted, true);
            Text("B 随时调整    /    Esc 放弃这次修改    /    不重置战斗与冷却", x + 32, y + 674, 807, 44, 17, ivory, true);
            if (waitingForFirstMove) Button("P   开局配装", x + 849, y + 653, 155, 57, () => { toggleRules(false); menu.ResetBuild(); }, false, 18);
            Button("应用并战斗  Enter", x + 1016, y + 644, 242, 73, () => toggleRules(false), true, 22);
        }
    }
}
